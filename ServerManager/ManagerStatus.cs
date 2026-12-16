using System.Text.Json;
using System.Text.Json.Serialization;

namespace ServerManager
{
    // Snapshot written to ServerManager_status.json and returned by the local API.
    // Property names become camelCase in the JSON (state, serverExe, pid, ...).
    public class ManagerStatus
    {
        public string State { get; set; } = "Stopped";
        public string ServerExe { get; set; } = string.Empty;
        public int Pid { get; set; }
        public long UptimeSeconds { get; set; }
        public DateTime? StartTimeUtc { get; set; }
        public bool AutoRestart { get; set; }
        public int? LastExitCode { get; set; }
        public DateTime? LastExitTimeUtc { get; set; }
        public string? LastUpdateResult { get; set; }
        public DateTime? LastUpdateTimeUtc { get; set; }
        public string ManagerVersion { get; set; } = string.Empty;
        public DateTime UpdatedAtUtc { get; set; }
    }

    // What every API and command-line call prints: { ok, message, status }.
    public class ApiReply
    {
        public bool Ok { get; set; }
        public string Message { get; set; } = string.Empty;
        public ManagerStatus? Status { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[]? Lines { get; set; }

        // Text a game telnet console sent back. Only set for a console command.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Reply { get; set; }

        public static ApiReply Success(string message, ManagerStatus status)
        {
            return new ApiReply { Ok = true, Message = message, Status = status };
        }

        public static ApiReply Fail(string message, ManagerStatus? status = null)
        {
            return new ApiReply { Ok = false, Message = message, Status = status };
        }
    }

    static class BotJson
    {
        // Pretty, so a person can open the status file and read it.
        public static readonly JsonSerializerOptions File = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        // One line, so the command-line tool can print it cleanly.
        public static readonly JsonSerializerOptions Api = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }
}
