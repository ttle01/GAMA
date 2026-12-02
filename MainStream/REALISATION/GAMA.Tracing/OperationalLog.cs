using System;

namespace GAMA.Tracing
{
    /// <summary>
    /// Internal wrapper class for operational logs. In the current system, these are translated
    /// to Infra ICC based operational logs and passed on to Infra ICC for further processing.
    /// </summary>
    public class OperationalLog
    {
        #region Properties

        /// <summary>
        /// The ID of the item affected by the action associated with this log.
        /// </summary>
        public Guid EntryId { get; set; }

        /// <summary>
        /// Timestamp associated with the action for which this log was created.
        /// </summary>
        public DateTime EventTimeStamp { get; set; }

        /// <summary>
        /// The type of data entry to associate with this log
        /// </summary>
        public string EntryType { get; set; }

        /// <summary>
        /// The operation type of the action associated with this log.
        /// </summary>
        public string OperationType { get; set; }

        /// <summary>
        /// The name of the profile(s) active at the moment the action associated with this log occured.
        /// </summary>
        public string ProfileId { get; set; }

        /// <summary>
        /// The name of the user active at the moment the action associated with this log occured.
        /// </summary>
        public string UserId { get; set; }

        public string ItemId { get; set; }

        public string Location { get; set; }

        /// <summary>
        /// The name of the machine on which the action associated with this log occured.
        /// </summary>
        public string MachineName { get; set; }

        public virtual string CreateLogSynopsys()
        {
            return null;
        }
        public virtual LogExtension CreateLogExtension()
        {
            return null;
        }

        #endregion

    }
}