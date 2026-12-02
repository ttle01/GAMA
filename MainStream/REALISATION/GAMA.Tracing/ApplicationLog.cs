using System;

namespace GAMA.Tracing
{
	/// <summary>
	/// Enumeration of application log types based on the similar Infra ICC based enumeration.
	/// </summary>
	public enum ApplicationLogType
	{
		ApplicationStart,
		ApplicationStop,
		ApplicationException
	}

	/// <summary>
	/// Internal wrapper class for application logs. In the current system, these are translated
	/// to Infra ICC based application logs and passed on to Infra ICC for further processing.
	/// </summary>
	public class ApplicationLog
	{
		#region Properties

		/// <summary>
		/// Timestamp associated with the action for which this log was created.
		/// </summary>
		public DateTime EventTimeStamp { get; set; }

		/// <summary>
		/// The type of application log associated with this log.
		/// </summary>
		public ApplicationLogType Type { get; set; }

		/// <summary>
		/// The name of the application associated with this log.
		/// </summary>
		public string ApplicationName { get; set; }

		/// <summary>
		/// The administrator friendly message to log.
		/// </summary>
		public string AdmistratorFriendlyMessage { get; set; }

		#endregion

		#region Constructors

		/// <summary>
		/// Initializes a new instance of <see cref="ApplicationLog"/>
		/// </summary>
		/// <param name="timeStamp">Timestamp associated with the action for which this log was created.</param>
		public ApplicationLog(DateTime timeStamp)
		{
			EventTimeStamp = timeStamp;
		}

		#endregion
	}
}