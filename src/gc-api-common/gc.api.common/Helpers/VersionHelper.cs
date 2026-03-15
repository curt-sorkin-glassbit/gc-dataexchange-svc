using System;
using System.Globalization;
using System.Runtime;
using System.Reflection;
using gb.models.extensions;
using gc.models.canon.telemetry;
using Microsoft.Identity.Client;

namespace gc.api.common.helpers
{
    public class VersionHelper
    {


        public static BuildInfo GetBuildInfo()
        {
            return BuildInfo.Create(
                GetOperatingSystem() ?? string.Empty,
                GetDotNetVersion() ?? string.Empty,
                GetEntryAssemblyVersion() ?? string.Empty,
                GetLastAssemblyBuild() ?? string.Empty
            );
        }


        public static BuildInfo GetBuildInfo(Assembly assembly)
        {
            return BuildInfo.Create(
                GetOperatingSystem() ?? string.Empty,
                GetDotNetVersion(assembly) ?? string.Empty,
                GetEntryAssemblyVersion(assembly) ?? string.Empty,
                GetBuildDate(assembly).ToIso8601()
            );
        }



        private static string? GetOperatingSystem()
        {
            string osPlatform = System.Runtime.InteropServices.RuntimeInformation.OSDescription;
            return osPlatform;
        }

        private static string? GetDotNetVersion()
        {
            string? aspDotnetVersion = Assembly.GetEntryAssembly()?
                .GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?
                .FrameworkName;
            return aspDotnetVersion;
        }

        private static string? GetDotNetVersion(Assembly assembly)
        {
            string? aspDotnetVersion = assembly
                .GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()?
                .FrameworkName;
            return aspDotnetVersion;
        }

        private static string? GetEntryAssemblyVersion()
        {
            //string appVersion = Assembly.GetEntryAssembly().GetCustomAttribute().Version;
            var ver = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return ver;
        }

        private static string? GetEntryAssemblyVersion(Assembly assembly)
        {
            //string appVersion = Assembly.GetEntryAssembly().GetCustomAttribute().Version;
            var ver = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            return ver;
        }


        private static DateTime GetBuildDate(Assembly assembly)
        {
            const string BuildVersionMetadataPrefix = "+build";

            var attribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
            if (attribute?.InformationalVersion != null)
            {
                var value = attribute.InformationalVersion;
                var index = value.IndexOf(BuildVersionMetadataPrefix);
                if (index >= 0)
                {
                    value = value.Substring(index + BuildVersionMetadataPrefix.Length);
                    if (DateTime.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result))
                    {
                        return result;
                    }
                }
            }

            return default;
        }



        private static string? GetLastAssemblyBuild()
        {
            var entryAssembly = Assembly.GetEntryAssembly();
            if (entryAssembly == null) return null;
            var buildDate = GetBuildDate(entryAssembly);
            if (buildDate == default) return null;
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(buildDate.ToUniversalTime(), TimeZoneInfo.Local);
            return localTime.ToString("dd-MMM-yyyy hh:mm:sstt") + " " + TimeZoneInfo.Local.Id;
        }




    }
}
