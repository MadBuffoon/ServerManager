namespace ServerManager
{
    public class Config
    {
        public string ExePath { get; set; } = string.Empty;
        public string LaunchOptions { get; set; } = string.Empty;
        public int RestartDelaySeconds { get; set; } = 10;
        public int LastStartedPID { get; set; } = 0;
        public DateTime StartTime { get; set; } = DateTime.MinValue;
        public bool AutoRestart { get; set; } = true;
        public int AppID { get; set; } = 0; // Steam App ID
        public string SteamCmdPath { get; set; } = string.Empty; // steamcmd.exe path
        // Kept so old config files still load. It does not turn the log file on or off.
        // The file is always written. See AppLog.
        public bool EnableLogging { get; set; } = true;
        // 0 means the local API is off. 8790 is a good port to turn it on.
        public int ApiPort { get; set; } = 0;
        // If this is not empty, HTTP calls must send the header X-Api-Token.
        public string ApiToken { get; set; } = string.Empty;
    }
}