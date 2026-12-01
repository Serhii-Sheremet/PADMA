using System.Reflection;

namespace PADMA.Core.Utilities
{
    /// <summary>
    /// Values injected at build time from secrets.props (or environment variables)
    /// via AssemblyMetadataAttribute. Empty when not provided.
    /// </summary>
    public static class BuildSecrets
    {
        public static string SyncfusionLicenseKey => Get("SyncfusionLicenseKey");
        public static string EmailJsServiceId => Get("EmailJsServiceId");
        public static string EmailJsTemplateId => Get("EmailJsTemplateId");

        private static string Get(string key) =>
            typeof(BuildSecrets).Assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == key)?.Value ?? string.Empty;
    }
}
