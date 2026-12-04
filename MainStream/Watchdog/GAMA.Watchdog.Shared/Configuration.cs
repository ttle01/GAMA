using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Gama.Watchdog
{
    public sealed class WatchdogConfiguration
    {
        public string ApplicationsRoot { get; set; }
        public string MaintenanceRoot { get; set; }
        public string UserSid { get; set; }
        public int SessionId { get; set; }
        public int PollSeconds { get; set; }
        public List<ApplicationConfiguration> Applications { get; set; }

        public static WatchdogConfiguration Load(string path)
        {
            var result = JsonConvert.DeserializeObject<WatchdogConfiguration>(File.ReadAllText(path));
            if (result == null) throw new InvalidDataException("Configuration is empty.");
            result.Validate();
            return result;
        }

        public void Validate()
        {
            if (!IsAbsolutePath(ApplicationsRoot) || !IsAbsolutePath(MaintenanceRoot))
                throw new InvalidDataException("Both root paths must be absolute.");
            if (string.IsNullOrWhiteSpace(UserSid) || SessionId <= 0 || PollSeconds < 2 || PollSeconds > 3600)
                throw new InvalidDataException("UserSid, interactive SessionId and PollSeconds (2-3600) are required.");
            if (Applications == null || Applications.Count == 0)
                throw new InvalidDataException("At least one application is required.");
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var app in Applications)
            {
                if (app == null || string.IsNullOrEmpty(app.Id) ||
                    app.Id.Length > 80 || app.Id.Any(c => !((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) ||
                    !ids.Add(app.Id))
                    throw new InvalidDataException("Application IDs must be unique ASCII letters, digits, hyphens or underscores.");
                var executable = Resolve(app.Executable);
                Resolve(app.Settings);
                if (!string.Equals(Path.GetExtension(executable), ".exe", StringComparison.OrdinalIgnoreCase) || !paths.Add(executable))
                    throw new InvalidDataException("Executable paths must be unique .exe files.");
            }
        }

        public static bool IsAbsolutePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var root = Path.GetPathRoot(path);
            return !string.IsNullOrEmpty(root) &&
                ((root.Length >= 3 && root[1] == ':' && (root[2] == '\\' || root[2] == '/')) ||
                 (root.StartsWith(@"\\", StringComparison.Ordinal) && root.TrimEnd('\\', '/').Split('\\').Length >= 4));
        }

        public string Resolve(string relative)
        {
            if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative))
                throw new InvalidDataException("Application paths must be relative to ApplicationsRoot.");
            var root = Path.GetFullPath(ApplicationsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var path = Path.GetFullPath(Path.Combine(root, relative));
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Application path escapes ApplicationsRoot.");
            return path;
        }

        public string LockPath(ApplicationConfiguration app)
        {
            return Path.Combine(Path.GetFullPath(MaintenanceRoot), app.Id + ".lock");
        }
    }

    public sealed class ApplicationConfiguration
    {
        public string Id { get; set; }
        public string Executable { get; set; }
        public string Settings { get; set; }
        public string Arguments { get; set; }
    }

    public static class Policy
    {
        public static bool AutostartEnabled(string settingsPath)
        {
            var json = JObject.Parse(File.ReadAllText(settingsPath));
            var value = json["Autostart"];
            if (value == null) return true;
            if (value.Type != JTokenType.Boolean)
                throw new InvalidDataException("Autostart must be a JSON boolean.");
            return value.Value<bool>();
        }

        public static bool IsMaintenanceLocked(string root, string lockPath)
        {
            File.GetAttributes(root);
            try { File.GetAttributes(lockPath); return true; }
            catch (FileNotFoundException) { return false; }
        }
    }
}
