using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace GAMA.Client
{
    internal static class UxThemeHelper
    {
        [DllImport("uxtheme.dll", CharSet = CharSet.Auto)]
        [ResourceExposure(ResourceScope.None)]
        public static extern void SetThemeAppProperties(int Flags);

        public static void ApplyThemeAppProperties()
        {
            SetThemeAppProperties(0);
        }
    }
}




