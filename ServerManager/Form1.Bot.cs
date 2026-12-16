using System.Diagnostics;
using System.IO.Pipes;
using System.Net;
using System.Text;
using System.Text.Json;

namespace ServerManager
{
    // Status file, log file, localhost API, and the command pipe.
    // Commands run on the UI thread and call the same methods as the buttons.
    public partial class Form1
    {
        private readonly string _statusPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerManager_status.json");
        private readonly object _statusLock = new();

        private static readonly string ManagerVersion =
            typeof(Form1).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";

        private bool _isStarting;
        private int _statusTick;
        private string _lastStatusKey = string.Empty;
        private bool _statusWriteFailed;
        private bool _botStarted;

        private int? _lastExitCode;
        private DateTime? _lastExitTimeUtc;
        private string? _lastUpdateResult;
        private DateTime? _lastUpdateTimeUtc;

        private CancellationTokenSource? _botCancel;
        private HttpListener? _listener;

        // Called once the window is open and the config has been read.
        private void StartBotControl()
        {
            _botStarted = true;
            _botCancel = new CancellationTokenSource();
            WriteStatusFile();
            _ = Task.Run(() => PipeLoop(_botCancel.Token));
            StartHttpListener();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _botCancel?.Cancel();
            HttpListener? listener = _listener;
            _listener = null;
            try
            {
                listener?.Stop();
            }
            catch (Exception)
            {
                // Already stopped.
            }

            listener?.Close();
            base.OnFormClosing(e);
        }

        private void RememberExit(int exitCode)
        {
            if (exitCode >= 0)
                _lastExitCode = exitCode;
            _lastExitTimeUtc = DateTime.UtcNow;
            WriteStatusFile();
        }

        private void RememberUpdate(string result)
        {
            _lastUpdateResult = result;
            _lastUpdateTimeUtc = DateTime.UtcNow;
            WriteStatusFile();
        }

        private void NoteStatusMaybeChanged()
        {
            ManagerStatus status = BuildStatus();
            string key = StatusKey(status);
            lock (_statusLock)
            {
                if (key == _lastStatusKey)
                    return;
            }

            WriteStatusFile(status);
        }

        private static string StatusKey(ManagerStatus status)
        {
            return string.Join('|',
                status.State,
                status.Pid,
                status.AutoRestart,
                status.LastExitCode,
                status.LastExitTimeUtc?.ToString("o"),
                status.LastUpdateResult,
                status.LastUpdateTimeUtc?.ToString("o"),
                status.ServerExe);
        }

        private void WriteStatusFile()
        {
            WriteStatusFile(BuildStatus());
        }

        // Write to a temp file, then replace. Readers never see a half-written file.
        private void WriteStatusFile(ManagerStatus status)
        {
            try
            {
                status.UpdatedAtUtc = DateTime.UtcNow;
                string json = JsonSerializer.Serialize(status, BotJson.File);
                string tempPath = _statusPath + ".tmp";
                lock (_statusLock)
                {
                    File.WriteAllText(tempPath, json);
                    File.Move(tempPath, _statusPath, overwrite: true);
                    _lastStatusKey = StatusKey(status);
                }

                _statusWriteFailed = false;
            }
            catch (Exception ex)
            {
                if (_statusWriteFailed)
                    return;
                _statusWriteFailed = true;
                AppLog.Error("App", "Could not write the status file.", ex);
            }
        }

        private ManagerStatus BuildStatus()
        {
            var status = new ManagerStatus
            {
                State = CurrentState(),
                ServerExe = _config.ExePath ?? string.Empty,
                AutoRestart = _config.AutoRestart,
                LastExitCode = _lastExitCode,
                LastExitTimeUtc = _lastExitTimeUtc,
                LastUpdateResult = _lastUpdateResult,
                LastUpdateTimeUtc = _lastUpdateTimeUtc,
                ManagerVersion = ManagerVersion,
                UpdatedAtUtc = DateTime.UtcNow
            };

            Process? process = GetTargetProcess();
            if (process != null && !SafeHasExited(process))
            {
                try
                {
                    status.Pid = process.Id;
                    status.StartTimeUtc = process.StartTime.ToUniversalTime();
                    TimeSpan uptime = DateTime.Now - process.StartTime;
                    if (uptime < TimeSpan.Zero)
                        uptime = TimeSpan.Zero;
                    status.UptimeSeconds = (long)uptime.TotalSeconds;
                }
                catch (Exception)
                {
                    status.Pid = 0;
                }
            }

            return status;
        }

        private string CurrentState()
        {
            if (_isUpdating)
                return "Updating";
            if (_restartPending)
                return "Restarting";
            if (_isStarting)
                return "Starting";
            if (IsServerRunning())
                return "Running";
            return "Stopped";
        }

        private static string[] ReadLogTail(int lines) => AppLog.ReadTail(lines);

        // http://127.0.0.1:port/ is allowed for a normal user on Windows.
        // http://+:port/ is not: that needs an admin URL reservation and would listen on the network.
        private void StartHttpListener()
        {
            int port = _config.ApiPort;
            if (port <= 0)
            {
                AppLog.Info("Api", "Local API is off (ApiPort is 0).");
                return;
            }
            if (port > 65535)
            {
                AppLog.Warn("Api", $"API port {port} is not valid. The local API is off.");
                return;
            }

            var listener = new HttpListener();
            try
            {
                listener.Prefixes.Add($"http://127.0.0.1:{port}/");
                listener.Start();
            }
            catch (Exception ex)
            {
                AppLog.Error("Api", $"Could not start the local API on port {port}.", ex);
                listener.Close();
                return;
            }

            _listener = listener;
            AppLog.Info("Api", $"Listening on http://127.0.0.1:{port}/");
            CancellationToken token = _botCancel?.Token ?? CancellationToken.None;
            _ = Task.Run(() => HttpLoop(listener, token));
        }

        private void RestartHttpListener()
        {
            HttpListener? old = _listener;
            _listener = null;
            if (old != null)
            {
                try
                {
                    old.Stop();
                }
                catch (Exception)
                {
                    // Already stopped.
                }

                old.Close();
            }

            StartHttpListener();
        }

        private async Task HttpLoop(HttpListener listener, CancellationToken token)
        {
            while (!token.IsCancellationRequested && ReferenceEquals(_listener, listener))
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = await listener.GetContextAsync();
                }
                catch (Exception)
                {
                    break;
                }

                _ = Task.Run(() => HandleHttpAsync(ctx));
            }
        }

        private async Task HandleHttpAsync(HttpListenerContext ctx)
        {
            try
            {
                if (!TokenOk(ctx.Request))
                {
                    AppLog.Warn("Api", "Rejected " + ctx.Request.HttpMethod + " " + (ctx.Request.Url?.AbsolutePath ?? "/") + ". Missing or wrong X-Api-Token.");
                    await WriteHttpAsync(ctx, 401, ApiReply.Fail("Missing or wrong X-Api-Token header."));
                    return;
                }

                string path = (ctx.Request.Url?.AbsolutePath ?? "/").TrimEnd('/');
                string method = ctx.Request.HttpMethod.ToUpperInvariant();
                ApiReply reply;
                int code = 200;

                if (method == "GET" && path.Equals("/status", StringComparison.OrdinalIgnoreCase))
                {
                    reply = ApiReply.Success("Status.", BuildStatus());
                }
                else if (method == "GET" && path.Equals("/players", StringComparison.OrdinalIgnoreCase))
                {
                    reply = await RunOnUiAsync(PlayersFromBotAsync);
                }
                else if (method == "GET" && path.Equals("/log", StringComparison.OrdinalIgnoreCase))
                {
                    int lines = 100;
                    string? raw = ctx.Request.QueryString["lines"];
                    if (!string.IsNullOrEmpty(raw) && int.TryParse(raw, out int parsed))
                        lines = Math.Clamp(parsed, 1, 2000);
                    reply = ApiReply.Success($"Last {lines} log lines.", BuildStatus());
                    reply.Lines = ReadLogTail(lines);
                }
                else if (method == "POST" && path.Equals("/start", StringComparison.OrdinalIgnoreCase))
                {
                    reply = await RunOnUiAsync(StartFromBotAsync);
                }
                else if (method == "POST" && path.Equals("/stop", StringComparison.OrdinalIgnoreCase))
                {
                    reply = await RunOnUiAsync(StopFromBotAsync);
                }
                else if (method == "POST" && path.Equals("/restart", StringComparison.OrdinalIgnoreCase))
                {
                    reply = await RunOnUiAsync(RestartFromBotAsync);
                }
                else if (method == "POST" && path.Equals("/update", StringComparison.OrdinalIgnoreCase))
                {
                    reply = await RunOnUiAsync(UpdateFromBotAsync);
                }
                else if (method == "POST" && path.Equals("/console", StringComparison.OrdinalIgnoreCase))
                {
                    string? gameCommand = ctx.Request.QueryString["command"];
                    if (string.IsNullOrWhiteSpace(gameCommand))
                    {
                        reply = ApiReply.Fail("Use ?command=saveworld (or whatever the game understands).", BuildStatus());
                        code = 400;
                    }
                    else
                    {
                        string commandText = gameCommand;
                        reply = await RunOnUiAsync(() => SendConsoleFromBotAsync(commandText));
                    }
                }
                else if (method == "POST" && path.Equals("/autorestart", StringComparison.OrdinalIgnoreCase))
                {
                    string? enabledRaw = ctx.Request.QueryString["enabled"];
                    if (!bool.TryParse(enabledRaw, out bool enabled))
                    {
                        reply = ApiReply.Fail("Use ?enabled=true or ?enabled=false.", BuildStatus());
                        code = 400;
                    }
                    else
                    {
                        bool turnOn = enabled;
                        reply = await RunOnUiAsync(() => SetAutoRestartFromBotAsync(turnOn));
                    }
                }
                else if (method != "GET" && method != "POST")
                {
                    reply = ApiReply.Fail("Use GET or POST.");
                    code = 405;
                }
                else
                {
                    reply = ApiReply.Fail("Unknown address. Try /status, /players, /log, /start, /stop, /restart, /update, /autorestart, or /console.");
                    code = 404;
                }

                LogApiCall(method, path, reply);
                await WriteHttpAsync(ctx, code, reply);
            }
            catch (Exception ex)
            {
                try
                {
                    AppLog.Error("Api", "HTTP request failed.", ex);
                    await WriteHttpAsync(ctx, 500, ApiReply.Fail(ex.Message));
                }
                catch (Exception)
                {
                    // The client has gone away.
                }
            }
            finally
            {
                try
                {
                    ctx.Response.OutputStream.Close();
                }
                catch (Exception)
                {
                    // Already closed.
                }
            }
        }

        private bool TokenOk(HttpListenerRequest request)
        {
            string expected = (_config.ApiToken ?? string.Empty).Trim();
            if (expected.Length == 0)
                return true;

            string provided = request.Headers["X-Api-Token"] ?? string.Empty;
            if (expected.Length != provided.Length)
                return false;

            // Compare every character so a wrong token does not finish early.
            int diff = 0;
            for (int i = 0; i < expected.Length; i++)
                diff |= expected[i] ^ provided[i];
            return diff == 0;
        }

        // Reads (status, log) are DEBUG so they stay in the file without filling the window.
        private static void LogApiCall(string source, string command, ApiReply reply)
        {
            string text = $"{source} {command} -> {(reply.Ok ? "ok" : "fail")}: {reply.Message}";
            bool readOnly = command.Equals("status", StringComparison.OrdinalIgnoreCase)
                || command.Equals("/status", StringComparison.OrdinalIgnoreCase)
                || command.Equals("/log", StringComparison.OrdinalIgnoreCase);
            if (readOnly)
                AppLog.Debug("Api", text);
            else
                AppLog.Info("Api", text);
        }

        private static async Task WriteHttpAsync(HttpListenerContext ctx, int code, ApiReply reply)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(reply, BotJson.Api));
            ctx.Response.StatusCode = code;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes);
        }

        private async Task PipeLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                // A few slots, so --status can connect while --update is still waiting on SteamCMD.
                var pipe = new NamedPipeServerStream(
                    LocalControl.PipeName,
                    PipeDirection.InOut,
                    4,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                try
                {
                    await pipe.WaitForConnectionAsync(token);
                }
                catch (OperationCanceledException)
                {
                    pipe.Dispose();
                    break;
                }
                catch (Exception ex)
                {
                    pipe.Dispose();
                    if (token.IsCancellationRequested)
                        break;
                    AppLog.Error("Api", "Control pipe failed while waiting for a command.", ex);
                    try
                    {
                        await Task.Delay(1000, token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }

                    continue;
                }

                _ = Task.Run(() => HandlePipeAsync(pipe, token));
            }
        }

        private async Task HandlePipeAsync(NamedPipeServerStream pipe, CancellationToken token)
        {
            try
            {
                using (pipe)
                {
                    string line = await LocalControl.ReadLineAsync(pipe, token);
                    ApiReply reply = await DispatchPipeCommandAsync(line);
                    LogApiCall("CLI", line.Trim(), reply);
                    // One line, then wait until the other process has read it.
                    // Closing the pipe first makes that process's read fail and it reports "not running".
                    await LocalControl.WriteLineAsync(pipe, JsonSerializer.Serialize(reply, BotJson.Api), token);
                    try
                    {
                        pipe.WaitForPipeDrain();
                    }
                    catch (IOException)
                    {
                        // The client already read the line and disconnected.
                    }
                }
            }
            catch (Exception ex)
            {
                if (!token.IsCancellationRequested)
                    AppLog.Error("Api", "Control pipe request failed.", ex);
            }
        }

        private Task<ApiReply> DispatchPipeCommandAsync(string command)
        {
            string trimmed = command.Trim();
            // Keep the game command's capitalisation. "console saveworld" must not become "console saveworld" via a lowercased switch.
            if (trimmed.StartsWith("console ", StringComparison.OrdinalIgnoreCase))
            {
                string gameCommand = trimmed[8..].Trim();
                return RunOnUiAsync(() => SendConsoleFromBotAsync(gameCommand));
            }

            switch (trimmed.ToLowerInvariant())
            {
                case "status":
                    return Task.FromResult(ApiReply.Success("Status.", BuildStatus()));
                case "players":
                    return RunOnUiAsync(PlayersFromBotAsync);
                case "start":
                    return RunOnUiAsync(StartFromBotAsync);
                case "stop":
                    return RunOnUiAsync(StopFromBotAsync);
                case "restart":
                    return RunOnUiAsync(RestartFromBotAsync);
                case "update":
                    return RunOnUiAsync(UpdateFromBotAsync);
                default:
                    return Task.FromResult(ApiReply.Fail("Unknown command. Use status, players, start, stop, restart, update, or console <command>."));
            }
        }

        // Queue the work on the UI thread and wait for it without freezing that thread.
        private Task<ApiReply> RunOnUiAsync(Func<Task<ApiReply>> work)
        {
            if (IsDisposed)
                return Task.FromResult(ApiReply.Fail("Server Manager is closing."));

            var done = new TaskCompletionSource<ApiReply>(TaskCreationOptions.RunContinuationsAsynchronously);
            try
            {
                BeginInvoke(async () =>
                {
                    try
                    {
                        done.TrySetResult(await work());
                    }
                    catch (Exception ex)
                    {
                        done.TrySetResult(ApiReply.Fail(ex.Message, BuildStatus()));
                    }
                });
            }
            catch (InvalidOperationException)
            {
                done.TrySetResult(ApiReply.Fail("Server Manager is closing."));
            }

            return done.Task;
        }

        private Task<ApiReply> StartFromBotAsync()
        {
            if (_isUpdating || _isStopping || _restartPending)
                return Task.FromResult(ApiReply.Fail("Server Manager is busy.", BuildStatus()));
            if (IsServerRunning())
                return Task.FromResult(ApiReply.Success("Server is already running.", BuildStatus()));
            if (string.IsNullOrWhiteSpace(_config.ExePath) || !File.Exists(_config.ExePath))
                return Task.FromResult(ApiReply.Fail("Exe path is missing. Set it in Settings.", BuildStatus()));

            bool started = StartTargetProcess();
            UpdateUptime();
            return Task.FromResult(started
                ? ApiReply.Success("Server started.", BuildStatus())
                : ApiReply.Fail("Could not start the server. See the log.", BuildStatus()));
        }

        private async Task<ApiReply> SendConsoleFromBotAsync(string gameCommand)
        {
            if (string.IsNullOrWhiteSpace(gameCommand))
                return ApiReply.Fail("No console command was given.", BuildStatus());
            if (_isStopping || _isUpdating)
                return ApiReply.Fail("Server Manager is busy stopping or updating.", BuildStatus());

            string method = ShutdownMethodName();
            if (method == "Palworld")
            {
                // Palworld has no telnet console here. A one-line command is broadcast with /announce.
                AppLog.Info("Palworld", "Announce from a script: " + gameCommand.Trim());
                PalworldRest.Endpoint endpoint = PalworldRest.Resolve(_config);
                PalworldRest.Result result = await PalworldRest.Announce(endpoint, gameCommand.Trim(), CancellationToken.None);
                return new ApiReply
                {
                    Ok = result.Ok,
                    Message = result.Ok ? "Announcement sent." : result.Error,
                    Status = BuildStatus(),
                    Reply = result.Body
                };
            }

            if (method != "Telnet")
                return ApiReply.Fail("Console commands need Telnet or Palworld REST selected as the shutdown method.", BuildStatus());

            AppLog.Info("Telnet", "Console command from a script: " + gameCommand.Trim());
            GameTelnet.Result telnet = await GameTelnet.RunAsync(
                _config.TelnetHost,
                _config.TelnetPort,
                _config.TelnetPassword,
                new[] { gameCommand.Trim() },
                TimeSpan.FromSeconds(3),
                "Telnet",
                CancellationToken.None);

            return new ApiReply
            {
                Ok = telnet.Connected,
                Message = telnet.Connected ? "Console command sent." : telnet.Error,
                Status = BuildStatus(),
                Reply = telnet.Text
            };
        }

        private async Task<ApiReply> PlayersFromBotAsync()
        {
            string method = ShutdownMethodName();
            if (method == "Palworld")
            {
                PalworldRest.Endpoint endpoint = PalworldRest.Resolve(_config);
                PalworldRest.Result result = await PalworldRest.GetPlayers(endpoint, CancellationToken.None);
                string summary = result.Ok ? DescribePlayers(result.Body) : result.Error;
                return new ApiReply
                {
                    Ok = result.Ok,
                    Message = summary,
                    Status = BuildStatus(),
                    Reply = result.Body
                };
            }

            if (method == "Telnet")
            {
                if (string.IsNullOrWhiteSpace(_config.TelnetPlayersCommand))
                    return ApiReply.Fail("No telnet players command is set. For Palworld use the Palworld REST shutdown method. For a telnet game, set Telnet players command in Settings.", BuildStatus());

                GameTelnet.Result telnet = await GameTelnet.RunAsync(
                    _config.TelnetHost,
                    _config.TelnetPort,
                    _config.TelnetPassword,
                    new[] { _config.TelnetPlayersCommand.Trim() },
                    TimeSpan.FromSeconds(3),
                    "Telnet",
                    CancellationToken.None);
                return new ApiReply
                {
                    Ok = telnet.Connected,
                    Message = telnet.Connected ? "Players command sent." : telnet.Error,
                    Status = BuildStatus(),
                    Reply = telnet.Text
                };
            }

            return ApiReply.Fail("Shutdown method is None, so Server Manager cannot ask the game who is online.", BuildStatus());
        }

        private static string DescribePlayers(string body)
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("players", out JsonElement players) && players.ValueKind == JsonValueKind.Array)
                    return players.GetArrayLength() + " player(s) online.";
            }
            catch (JsonException)
            {
                // The body is still returned in reply.
            }

            return "Player list received.";
        }

        private async Task<ApiReply> StopFromBotAsync()
        {
            if (_isUpdating || _restartPending)
                return ApiReply.Fail("Server Manager is busy.", BuildStatus());
            if (!IsServerRunning())
                return ApiReply.Success("Server is already stopped.", BuildStatus());

            _exitReason = "user-requested";
            bool stopped = await StopServerAsync();
            return stopped
                ? ApiReply.Success("Server stopped. Players were disconnected.", BuildStatus())
                : ApiReply.Fail("Could not stop the server. It is still tracked.", BuildStatus());
        }

        private async Task<ApiReply> RestartFromBotAsync()
        {
            if (_isUpdating || _isStopping || _restartPending)
                return ApiReply.Fail("Server Manager is busy.", BuildStatus());

            if (IsServerRunning())
            {
                _exitReason = "user-requested";
                bool stopped = await StopServerAsync();
                if (!stopped)
                    return ApiReply.Fail("Could not stop the server, so it was not restarted.", BuildStatus());
            }

            // Same delay the crash-restart path uses, then the normal start.
            await RestartGameAfterDelayAsync();
            return IsServerRunning()
                ? ApiReply.Success("Server restarted. Players were disconnected.", BuildStatus())
                : ApiReply.Fail("The server was stopped but did not start again. See the log.", BuildStatus());
        }

        private async Task<ApiReply> UpdateFromBotAsync()
        {
            if (_isUpdating || _isStopping || _restartPending)
                return ApiReply.Fail("Update already in progress.", BuildStatus());

            // No question box here. The caller already asked for the update.
            // UpdateServerAsync is the same method the Update button uses after Yes.
            bool wasRunning = IsServerRunning();
            await UpdateServerAsync(restartAfter: wasRunning);

            string result = _lastUpdateResult ?? "failed";
            string message = result switch
            {
                "success" when wasRunning => "Update succeeded. The server was started again.",
                "success" => "Update succeeded. The server was left stopped.",
                "cancelled" => "Update cancelled because the server could not be stopped.",
                "skipped" => "Update skipped. Check the SteamCMD path and App ID.",
                _ when wasRunning => "Update failed. The server was started again.",
                _ => "Update failed. The server was left stopped."
            };

            return new ApiReply { Ok = result == "success", Message = message, Status = BuildStatus() };
        }

        private Task<ApiReply> SetAutoRestartFromBotAsync(bool enabled)
        {
            // Setting the checkbox runs the same handler as a click, which saves the config.
            chkAutoRestart.Checked = enabled;
            return Task.FromResult(ApiReply.Success($"Auto Restart set to {enabled}.", BuildStatus()));
        }
    }
}
