using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ServerManager
{
    // Palworld's local REST API: http://127.0.0.1:8212/v1/api with Basic auth user "admin".
    internal static class PalworldRest
    {
        internal sealed class Endpoint
        {
            public string Host { get; init; } = "127.0.0.1";
            public int Port { get; init; }
            public string Password { get; init; } = string.Empty;
            public string Error { get; init; } = string.Empty;
            public bool Ok => Error.Length == 0;
            public string BaseUrl => $"http://{Host}:{Port}/v1/api";
        }

        internal sealed class Result
        {
            public bool Ok { get; init; }
            public string Body { get; init; } = string.Empty;
            public string Error { get; init; } = string.Empty;
        }

        // Host comes from Settings. Port and password come from the ini when that option is on,
        // so the admin password does not have to be copied into ServerManager_config.json.
        public static Endpoint Resolve(Config config)
        {
            string host = string.IsNullOrWhiteSpace(config.PalworldHost) ? "127.0.0.1" : config.PalworldHost.Trim();
            string? disabled = PalWorldSettings.DisabledMessage(config.ExePath);
            if (disabled != null)
                return new Endpoint { Host = host, Error = disabled };

            if (config.PalworldReadFromIni)
            {
                PalWorldSettings.Values? ini = PalWorldSettings.Read(config.ExePath);
                if (ini == null)
                {
                    return new Endpoint
                    {
                        Host = host,
                        Error = "Could not find PalWorldSettings.ini beside the server exe. Uncheck \"Read from PalWorldSettings.ini\" and type the port and admin password, or point Exe Path at PalServer.exe."
                    };
                }

                int port = ini.RestPort ?? config.PalworldPort;
                string password = ini.AdminPassword ?? string.Empty;
                if (password.Length == 0)
                    return new Endpoint { Host = host, Port = port, Error = "AdminPassword is empty in " + ini.Path + "." };
                AppLog.Info("Palworld", $"Using REST port {port} and AdminPassword from {ini.Path}. The password is not written to the log.");
                return new Endpoint { Host = host, Port = port, Password = password };
            }

            if (string.IsNullOrEmpty(config.PalworldAdminPassword))
                return new Endpoint { Host = host, Port = config.PalworldPort, Error = "Palworld admin password is empty. Set it in Settings, or turn on reading it from PalWorldSettings.ini." };

            return new Endpoint { Host = host, Port = config.PalworldPort, Password = config.PalworldAdminPassword };
        }

        public static Task<Result> GetInfo(Endpoint endpoint, CancellationToken cancellationToken) =>
            Send(endpoint, HttpMethod.Get, "/info", null, cancellationToken);

        public static Task<Result> GetPlayers(Endpoint endpoint, CancellationToken cancellationToken) =>
            Send(endpoint, HttpMethod.Get, "/players", null, cancellationToken);

        public static Task<Result> Save(Endpoint endpoint, CancellationToken cancellationToken) =>
            Send(endpoint, HttpMethod.Post, "/save", null, cancellationToken);

        public static Task<Result> Shutdown(Endpoint endpoint, int waitSeconds, string message, CancellationToken cancellationToken)
        {
            string json = JsonSerializer.Serialize(new { waittime = waitSeconds, message });
            return Send(endpoint, HttpMethod.Post, "/shutdown", json, cancellationToken);
        }

        public static Task<Result> ForceStop(Endpoint endpoint, CancellationToken cancellationToken) =>
            Send(endpoint, HttpMethod.Post, "/stop", null, cancellationToken);

        public static Task<Result> Announce(Endpoint endpoint, string message, CancellationToken cancellationToken)
        {
            string json = JsonSerializer.Serialize(new { message });
            return Send(endpoint, HttpMethod.Post, "/announce", json, cancellationToken);
        }

        private static async Task<Result> Send(Endpoint endpoint, HttpMethod method, string path, string? json, CancellationToken cancellationToken)
        {
            if (!endpoint.Ok)
                return new Result { Error = endpoint.Error };

            string url = endpoint.BaseUrl + path;
            AppLog.Info("Palworld", method.Method + " " + url);
            try
            {
                using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                using var request = new HttpRequestMessage(method, url);
                string token = Convert.ToBase64String(Encoding.UTF8.GetBytes("admin:" + endpoint.Password));
                request.Headers.Authorization = new AuthenticationHeaderValue("Basic", token);
                if (json != null)
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");

                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                string body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    AppLog.Warn("Palworld", path + " rejected the admin password (HTTP 401).");
                    return new Result { Error = "Palworld rejected the admin password (HTTP 401)." };
                }

                if (!response.IsSuccessStatusCode)
                {
                    AppLog.Warn("Palworld", path + " returned HTTP " + (int)response.StatusCode + " " + Trim(body));
                    return new Result { Error = path + " returned HTTP " + (int)response.StatusCode + ".", Body = body };
                }

                AppLog.Info("Palworld", path + " ok. " + Trim(body));
                return new Result { Ok = true, Body = body };
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                string message = "Could not reach the Palworld REST API at " + url + ". " + ex.Message
                    + " If RESTAPIEnabled is False in PalWorldSettings.ini, set it to True and restart the game server.";
                AppLog.Warn("Palworld", message);
                return new Result { Error = message };
            }
        }

        private static string Trim(string text)
        {
            string trimmed = (text ?? string.Empty).Trim().Replace('\n', ' ');
            return trimmed.Length > 400 ? trimmed[..400] + "..." : trimmed;
        }
    }
}
