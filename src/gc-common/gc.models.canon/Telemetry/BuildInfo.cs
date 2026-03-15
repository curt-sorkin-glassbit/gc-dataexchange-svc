using System;


namespace gc.models.canon.telemetry
{
    public class BuildInfo
    {
        public string? Os {get; set;}
        public string? CoreVersion {get; set;}
        public string? AppVersion {get; set;}
        public string? LastBuild {get; set;}

        public static BuildInfo Create(string os, string coreVersion, string appVersion, string lastBuild)
        {
            return new BuildInfo
            {
                Os = os,
                CoreVersion = coreVersion,
                AppVersion = appVersion,
                LastBuild = lastBuild
            };
        }
    }
}