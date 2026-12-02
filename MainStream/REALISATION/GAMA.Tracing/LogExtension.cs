using GAMA.Tracing.Controllers;
using System;
using System.Linq;

namespace GAMA.Tracing
{
    /// <summary>
    /// Extensible class to contain all extended information for all types of OIM
    /// operation logs.
    /// </summary>
    public partial class LogExtension : XmlDocumentSerializable<LogExtension>
    {
        // Maximum number of DomainCode elements.
        const int DomainCodeSize = 3;
        // Holds the writing index of the NEXT item to write into the array. 
        private int m_domainCodeNextIndex;

        // Initial number of ExtendedInfo elements.
        const int ExtendedInfoInitialSize = 25;
        // Current number of ExtendedInfo elements.
        private int m_extendedInfoCurrentSize;
        // Holds the writing index of the NEXT item to write into the array. 
        private int m_extendedInfoNextIndex;

        /// <summary>
        /// Add 1 DomainCode element to the LogExtension.
        /// </summary>
        /// <param name="info"> The element to add.</param>
        public void AddDomainCode(ExtendedInfo info)
        {
            // When adding the first domain code, create object as it does not yet exist.
            if (this.domainCodeField == null)
            {
                this.domainCodeField = new ExtendedInfo[DomainCodeSize];
                this.m_domainCodeNextIndex = 0;
            };

            // Enforce constraints of maximum number of domain codes.
			if (m_domainCodeNextIndex < DomainCodeSize)
			{
				this.domainCodeField[m_domainCodeNextIndex] = info;
				this.m_domainCodeNextIndex++;
			}
			else
			{
			    Tracer.TraceWarning(string.Format("DomaineCode maximum is {0}, DomaineCode for {1}-{2} have not been added ", new object[] { DomainCode.ToString(), info.Name, info.Value }));
			}

        }

        /// <summary>
        /// Overload - add a DomainCode element from individual field values.
        /// </summary>
        /// <param name="codeName"> The name / label of the DomainCode.</param>
        /// <param name="codeValue"> The value of the DomainCode.</param>
        /// <param name="codeOrder"> The nested key order of the DomainCode.</param>
        public void AddDomainCode(string codeName, string codeValue, int codeOrder)
        {
            ExtendedInfo info = new ExtendedInfo();
            info.Name = codeName;
            info.Value = codeValue;
            info.Order = codeOrder;
            info.OrderSpecified = true;

            this.AddDomainCode(info);
        }

        /// <summary>
        /// Add 1 ExtendedInfo element to the LogExtension.
        /// </summary>
        /// <param name="info">The element to add.</param>
        public void AddExtendedInfo(ExtendedInfo info)
        {
            // Increase the number of extended info elements as needed.
            // There is no need to check for a null array with the Resize() method.
            if (m_extendedInfoNextIndex >= m_extendedInfoCurrentSize)
            {
                this.m_extendedInfoCurrentSize += ExtendedInfoInitialSize;
                Array.Resize(ref this.extendedInfoField, this.m_extendedInfoCurrentSize);
            };

            this.extendedInfoField[m_extendedInfoNextIndex] = info;
            this.m_extendedInfoNextIndex++;
        }

        /// <summary>
        /// Overload without IsModified - add an ExtendedInfo element from individual field values.
        /// </summary>
        /// <param name="xName"> The name / label of the ExtendedInfo.</param>
        /// <param name="xValue"> The value of the ExtendedInfo.</param>
        /// <param name="xOrder"> The order in which to display this ExtendedInfo element.</param>
        public void AddExtendedInfo(string xName, string xValue, int xOrder)
        {
            ExtendedInfo info = new ExtendedInfo();
            info.Name = xName;
            info.Value = xValue;
            info.Order = xOrder;
            info.OrderSpecified = true;

            this.AddExtendedInfo(info);
        }

        /// <summary>
        /// Overload with IsModified - add an ExtendedInfo element from individual field values.
        /// </summary>
        /// <param name="xName"> The name / label of the ExtendedInfo.</param>
        /// <param name="xValue"> The value of the ExtendedInfo.</param>
        /// <param name="xOrder"> The order in which to display this ExtendedInfo element.</param>
        /// <param name="xIsModified"> Indicate whether this value was modified.</param>
        public void AddExtendedInfo(string xName, string xValue, int xOrder, bool xIsModified)
        {
            ExtendedInfo info = new ExtendedInfo();
            info.Name = xName;
            info.Value = xValue;
            info.Order = xOrder;
            info.OrderSpecified = true;
            info.IsModified = xIsModified;
            info.IsModifiedSpecified = true;

            this.AddExtendedInfo(info);
        }

        /// <summary>
        /// Add 1 ObjectInfo element to the LogExtension.
        /// </summary>
        /// <param name="info"> The element to add.</param>
        public void AddObjectInfo(ObjectInfo info)
        {
            // Only 1 object can be stored in each LogExtension.
			if (this.objectInfoField == null)
			{
				this.objectInfoField = info;
			}
			else
			{
			    Tracer.TraceWarning(
					string.Format("The object info ({0}-{1}) have not been added because an ObjectInfo already exist for the current LogExtension ({2}-{3})"
					, new object[] { info.Name, info.Object, this.objectInfoField.Name, this.objectInfoField.Object}));
			}
        }

        /// <summary>
        /// Overload - add an ObjectInfo element from individual field values.
        /// </summary>
        /// <param name="oName"> The name / label of the ObjectInfo.</param>
        /// <param name="oVersion"> The version of the object.</param>
        /// <param name="oObject"> the object serialised into a string value.</param>
        public void AddObjectInfo(string oName, string oVersion, string oObject, string oSubSystem)
        {
            ObjectInfo info = new ObjectInfo();
            info.Name = oName;
            info.Version = oVersion;
            info.Object = oObject;
            info.SubSystemName = oSubSystem;

            this.AddObjectInfo(info);
        }

        /// <summary>
        /// Add 1 StateChangeInfo to the LogExtension.
        /// </summary>
        /// <param name="info"> The element to add.</param>
        public void AddStateInfo(StateChangeInfo info)
        {
            // Only 1 state change info can be stored in each LogExtension.
            if (this.stateChangeField == null)
            {
                this.stateChangeField = info;
            }
            else
			{
			    Tracer.TraceWarning(
					string.Format("The new stateInfo ({0}) have not been added because a StateInfo already exist for the current LogExtension ({1})." 
					, new object[] { info.NewState, this.stateChangeField.NewState}));
			}
        }

        /// <summary>
        /// Overload - add a StateChangeInfo element from individual field values.
        /// </summary>
        /// <param name="prevState"> The previous state.</param>
        /// <param name="newState"> The new state.</param>
        public void AddStateInfo(string prevState, string newState)
        {
            StateChangeInfo info = new StateChangeInfo();
            info.PreviousState = prevState;
            info.NewState = newState;

            this.AddStateInfo(info);
        }

        public ExtendedInfo GetExtendedInfoByName(string name)
        {
            return ExtendedInfo.SingleOrDefault(extended => extended.Name.Equals(name));
        }
    }
}
