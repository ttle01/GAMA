# GAMA application watchdog

The Windows service authorizes one explicitly configured **interactive session** and supplies its configuration to a separately started session agent. The agent checks each configured executable and starts it in that session when absent. It never uses the service account's session to display applications. The service and agent must both be running; the agent retries when the service is unavailable. The agent does not start applications in disconnected sessions.

The service is the configuration authority; it does not install or launch the agent. The agent is an ordinary process running as the configured interactive user, so its environment and privileges are those of that user. Both sides authenticate the named-pipe peer: the service checks the client's SID and session, and the agent checks the server PID against the running `GamaWatchdog` service in SCM. The system supports one watchdog service and one target session per machine.

## Build and configure

Build `GAMA.Watchdog.sln` in Visual Studio 2022 with the .NET Framework 4.8 targeting pack and a .NET SDK that supports .NET Standard 2.0, or run `dotnet build GAMA.Watchdog.sln -c Release`. Deploy the service, agent and maintenance tool output directories with all their DLLs. The shared library targets .NET Standard 2.0; the executable components target .NET Framework 4.8. The maintenance tool must be installed separately from the monitored applications, so that it remains available during uninstall.

Copy `watchdog.example.json` to an administrator-controlled local path such as `C:\ProgramData\GAMA Watchdog\watchdog.json` and edit it. Create `MaintenanceRoot` ahead of time; it must survive application updates and uninstalls. List every application explicitly; the watchdog does not discover executables automatically.

* `ApplicationsRoot`: absolute common installation directory. `Executable` and `Settings` are relative paths beneath it. `Arguments` is the command line passed to the executable; its working directory is the executable's directory.
* `UserSid`: Windows SID of the interactive account, not necessarily the service account. `SessionId`: the exact nonzero Windows session ID selected by the operator. Obtain these with `whoami /user` in that user's session and `quser` respectively. Session IDs can change after logoff or reboot: update the protected configuration when the selected session changes. No fallback to another session is attempted.
* `PollSeconds`: 2 through 3600. `Id` is a stable, case-insensitive identifier, unique across the configured applications; use only ASCII letters, digits, `_` and `-`. Keep it and the maintenance directory unchanged through the entire install, update, rollback and uninstall.
* The settings file must be valid JSON. The top-level `Autostart` boolean disables startup only when `false`; an absent property enables startup. Missing, unreadable or malformed settings, and a non-boolean value, fail closed and are logged. The settings file is reread on each check.

The agent compares executable paths and session IDs, not just process names. It checks the maintenance sentinel and settings while holding the per-application gate through process creation. If a candidate process cannot be inspected, or the maintenance directory cannot be read, it logs the error and does not start that application. There is no crash-loop backoff beyond the polling interval.

The service reloads configuration for each agent request. Stop the agent and service before changing application IDs, paths, maintenance root, or user SID, and do not change them during maintenance. Changing a session ID requires selecting the intended user session again; restart the agent after changing it. An already authorized check can finish during a configuration change or session disconnect, so coordinate operational changes rather than relying on a configuration edit to stop an in-flight launch.

## Install and operate

1. Install the service using its full executable path and the configuration path as its single argument. For example, from an elevated PowerShell, using the actual deployment paths:

   ```powershell
   $credential = Get-Credential  # dedicated service account; grant "Log on as a service"
   New-Service -Name GamaWatchdog -BinaryPathName '"C:\Program Files\GAMA Watchdog\Service\GAMA.Watchdog.Service.exe" "C:\ProgramData\GAMA Watchdog\watchdog.json"' -Credential $credential -StartupType Automatic
   Start-Service GamaWatchdog
   ```

   Use Services or your deployment system to manage the account and credentials. Do not put a password on a command line or in the configuration.
2. Configure Windows Task Scheduler to start `GAMA.Watchdog.Agent.exe` at logon of the configured interactive account, with **Run only when user is logged on**. The task must run in the selected session; arrange a restart on failure and at reconnection if appropriate. It must not be a session-0 task or run under the service account unless that account is the intended interactive user. A second agent in the same session exits.
3. Ensure the configured session is active, then inspect the Application event log for `GAMA Watchdog` errors. Stop the scheduled agent and stop/delete the service when removing the watchdog. The agent does not terminate monitored applications on exit.

## MSI maintenance contract

Simply creating a file and then shutting down an application is **not sufficient**: a launch may already have passed the file check. Every installer and updater must use the following protocol for each affected ID. The supplied helper implements the same global named mutex as the agent and a persistent lock file. The installer must treat a nonzero helper exit code as failure and must not proceed.

1. Generate a fresh nonempty GUID for this operation. Before shutting down the application or changing any of its files, run the separately installed helper elevated:

   ```text
   GAMA.Watchdog.Maintenance.exe begin "C:\ProgramData\GAMA Watchdog\watchdog.json" SampleApp <operation-guid>
   ```

   `begin` waits for any in-flight launch, then atomically creates `MaintenanceRoot\SampleApp.lock` while holding the gate. If a lock already exists it fails; never treat that as permission to continue. Only after successful `begin` should the installer shut down the application, verify that it has exited, and modify files. The helper does not shut down the application.
2. Keep the sentinel in place throughout installation, update, uninstall, rollback, and all application file changes. Once the operation has successfully completed and its final application state is safe, run `end` with the **same** config path, ID and GUID:

   ```text
   GAMA.Watchdog.Maintenance.exe end "C:\ProgramData\GAMA Watchdog\watchdog.json" SampleApp <operation-guid>
   ```

   Another operation cannot clear this sentinel with a different GUID. For uninstall, stop the agent before `end`, then remove or disable the application entry before restarting the agent; do not remove its configuration or the helper before `end`.
3. On failure, cancellation, rollback failure, a crash, or an uncertain result, leave the lock in place. An administrator must inspect the installation and process state, finish or repair the operation, and explicitly clear the sentinel using the original GUID with `end`. If the GUID is unavailable or the sentinel is incomplete, an administrator can delete that one lock file **only after** verifying no maintenance or shutdown is in progress. Never automatically expire stale locks.

The Visual Studio Setup Projects custom-action UI alone does not guarantee a pre-shutdown, pre-file-change action and a post-transaction cleanup for every upgrade/uninstall path. Author and verify the actual MSI sequence with suitable MSI authoring tooling, or use an elevated deployment orchestrator that runs `begin`, stops the application, invokes and waits for `msiexec`, and runs `end` only after a known-safe result. Ensure all servicing paths, including major upgrades, rollback and direct uninstall, obey the protocol; a wrapper is unsafe if users can bypass it. MSI integration is deployment-specific and is not included in the existing application setup projects.

## Security and operations

Only trusted administrators/installers should be able to modify the service executable, configuration, helper, installation directories and maintenance directory or their parent directories. The service account needs read access to configuration; the interactive account needs read/traverse access to application files, settings and the maintenance directory, but **not** write/delete access to those protected locations. The installer needs write/delete access to the maintenance directory. Do not allow untrusted users to create junctions or symlinks in those trees: lexical path validation does not resolve reparse points. Protect the service and scheduled task configuration with administrative ACLs.

The named gate grants the configured user synchronize/modify access and administrators and SYSTEM full control. A compromised interactive account can therefore deny service by holding the gate, or launch its own processes; it is not a security boundary against that account. Restrict who can log on as the selected user, and restrict local access to the service account. The service's account need not be the interactive user; give it only the access required above. Avoid writable application settings and executable directories, which would let users change watchdog behavior or code.

Errors are recorded in the Windows Application event log. Ensure the relevant accounts can write to that log; if event logging fails, errors are also written to standard error. Monitor the service and scheduled task independently, as neither component can recover from its own permanent termination.

## Focused checks

Build the solution and run `GAMA.Watchdog.Tests\bin\Debug\net48\GAMA.Watchdog.Tests.exe` from an active interactive session. It exercises policy parsing, path containment, launch suppression, actual process launch and duplicate suppression, mutex coordination and maintenance ownership. Production deployment should additionally exercise the real service account, task, MSI update/uninstall and rollback in a disposable Windows VM.
