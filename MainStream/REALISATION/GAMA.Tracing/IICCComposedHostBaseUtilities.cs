using ALSTOM.INFRAICC.CommonServices.Diagnostics.Client.Blocks;
using ALSTOM.INFRAICC.CommonServices.Logging.Client.Blocks;
using ALSTOM.INFRAICC.Core.Hosts.Base;

namespace GAMA.Tracing
{
    public sealed class IICCComposedHostBaseUtilities
    {
        private static readonly IICCComposedHostBaseUtilities _instance = new IICCComposedHostBaseUtilities();

        private ComposedHostBase _hostBase;
        public static void Initialize(ComposedHostBase host)
        {
            HostBase = host;
        }

        public static IBlockLogging BlockLogging { get => HostBase?.Utilities?.BlockLogging; }
        public static string SystemAddress { get => HostBase?.Utilities?.SystemAddress; }
        public static BlockDatabaseTraceImpl BlockDatabaseTrace { get => HostBase?.Utilities?.BlockDatabaseTrace; }
        public static ComposedHostBase HostBase { get => _instance._hostBase; private set => _instance._hostBase = value; }

    }
}
