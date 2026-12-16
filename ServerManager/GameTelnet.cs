using System.Net.Sockets;
using System.Text;

namespace ServerManager
{
    // A small telnet client for game consoles (7 Days to Die, and others).
    // It answers the option handshake, sends a password only if the console asks,
    // then sends the commands you give it. It does not know any one game.
    internal static class GameTelnet
    {
        private const byte Iac = 255;
        private const byte Dont = 254;
        private const byte Do = 253;
        private const byte Wont = 252;
        private const byte Will = 251;
        private const byte Sb = 250;
        private const byte Se = 240;

        internal sealed class Result
        {
            public bool Connected { get; init; }
            public string Text { get; init; } = string.Empty;
            public string Error { get; init; } = string.Empty;
        }

        // Commands sent on a real stop: the "before" list, then the shutdown command.
        public static List<string> ShutdownCommands(Config config)
        {
            var commands = new List<string>();
            if (config.TelnetCommands != null)
            {
                foreach (string line in config.TelnetCommands)
                {
                    string trimmed = (line ?? string.Empty).Trim();
                    if (trimmed.Length > 0)
                        commands.Add(trimmed);
                }
            }

            string shutdown = (config.TelnetShutdownCommand ?? string.Empty).Trim();
            if (shutdown.Length > 0)
                commands.Add(shutdown);
            return commands;
        }

        public static async Task<Result> RunAsync(
            string? host,
            int port,
            string? password,
            IReadOnlyList<string> commands,
            TimeSpan readAfterCommand,
            string logArea,
            CancellationToken cancellationToken)
        {
            string where = string.IsNullOrWhiteSpace(host) ? "127.0.0.1" : host.Trim();
            if (port is < 1 or > 65535)
                return Fail($"Telnet port {port} is not valid.");

            AppLog.Info(logArea, $"Telnet connecting to {where}:{port}.");
            using var client = new TcpClient();
            try
            {
                using var connectLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                connectLimit.CancelAfter(TimeSpan.FromSeconds(5));
                await client.ConnectAsync(where, port, connectLimit.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                AppLog.Warn(logArea, $"Telnet timed out connecting to {where}:{port}.");
                return Fail($"Timed out connecting to {where}:{port}.");
            }
            catch (SocketException ex)
            {
                AppLog.Warn(logArea, $"Telnet could not connect to {where}:{port}. {ex.Message}");
                return Fail(ex.Message);
            }

            AppLog.Info(logArea, $"Telnet connected to {where}:{port}.");
            var text = new StringBuilder();
            try
            {
                NetworkStream stream = client.GetStream();
                // Read the banner. A password console usually asks during this wait.
                string banner = await ReadTextAsync(stream, TimeSpan.FromSeconds(2), password, text, logArea, cancellationToken);
                await MaybeSendPasswordAsync(stream, password, banner, logArea, cancellationToken);
                if (!string.IsNullOrEmpty(password) && banner.Contains("password", StringComparison.OrdinalIgnoreCase))
                {
                    string afterLogin = await ReadTextAsync(stream, TimeSpan.FromSeconds(2), password, text, logArea, cancellationToken);
                    LogConsoleText(logArea, afterLogin);
                }
                else
                {
                    LogConsoleText(logArea, banner);
                }

                foreach (string command in commands)
                {
                    AppLog.Info(logArea, "Telnet sending: " + command);
                    await SendLineAsync(stream, command, cancellationToken);
                    string reply = await ReadTextAsync(stream, readAfterCommand, password, text, logArea, cancellationToken);
                    LogConsoleText(logArea, reply);
                }

                return new Result { Connected = true, Text = Redact(text.ToString(), password).Trim() };
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                // The socket can close because the game is already shutting down. Still report that we connected.
                AppLog.Warn(logArea, "Telnet connection ended. " + ex.Message);
                return new Result
                {
                    Connected = true,
                    Text = Redact(text.ToString(), password).Trim(),
                    Error = ex.Message
                };
            }
        }

        private static async Task MaybeSendPasswordAsync(
            NetworkStream stream,
            string? password,
            string seen,
            string logArea,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(password))
                return;

            if (!seen.Contains("password", StringComparison.OrdinalIgnoreCase))
            {
                AppLog.Warn(logArea, "A telnet password is set, but the console did not ask for one. Commands will be sent without it.");
                return;
            }

            AppLog.Info(logArea, "Telnet asked for a password. Sending it. The password is not written to the log.");
            await SendLineAsync(stream, password, cancellationToken);
        }

        private static async Task SendLineAsync(NetworkStream stream, string line, CancellationToken cancellationToken)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(line + "\r\n");
            await stream.WriteAsync(bytes, cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        // Read until the console goes quiet, and answer telnet option bytes as they arrive.
        private static async Task<string> ReadTextAsync(
            NetworkStream stream,
            TimeSpan maxWait,
            string? password,
            StringBuilder allText,
            string logArea,
            CancellationToken cancellationToken)
        {
            var chunk = new StringBuilder();
            var buffer = new byte[1024];
            DateTime deadline = DateTime.UtcNow + maxWait;
            // 0 = normal text, 1 = saw IAC, 2 = waiting for an option byte, 3 = skipping a subnegotiation, 4 = saw IAC inside that.
            int phase = 0;
            byte pendingCommand = 0;
            bool lastWasCr = false;

            while (DateTime.UtcNow < deadline)
            {
                TimeSpan slice = deadline - DateTime.UtcNow;
                if (slice <= TimeSpan.Zero)
                    break;

                int read = await ReadSomeAsync(stream, buffer, slice, cancellationToken);
                if (read == 0)
                    break;
                if (read < 0)
                {
                    // Nothing arrived. If we already have text, the console is waiting.
                    if (chunk.Length > 0)
                        break;
                    continue;
                }

                for (int i = 0; i < read; i++)
                {
                    byte value = buffer[i];
                    if (phase == 3)
                    {
                        phase = value == Iac ? 4 : 3;
                        continue;
                    }

                    if (phase == 4)
                    {
                        phase = value == Se ? 0 : 3;
                        continue;
                    }

                    if (phase == 1)
                    {
                        if (value == Iac)
                        {
                            chunk.Append((char)255);
                            phase = 0;
                        }
                        else if (value == Sb)
                        {
                            phase = 3;
                        }
                        else if (value is Will or Wont or Do or Dont)
                        {
                            pendingCommand = value;
                            phase = 2;
                        }
                        else
                        {
                            phase = 0;
                        }

                        continue;
                    }

                    if (phase == 2)
                    {
                        // Refuse every option. Game consoles only need a plain pipe.
                        byte reply = pendingCommand is Do or Dont ? Wont : Dont;
                        await stream.WriteAsync(new byte[] { Iac, reply, value }, cancellationToken);
                        AppLog.Debug(logArea, $"Telnet option {pendingCommand} {value} refused.");
                        phase = 0;
                        continue;
                    }

                    if (value == Iac)
                    {
                        phase = 1;
                        continue;
                    }

                    if (value == 13)
                    {
                        chunk.Append('\n');
                        lastWasCr = true;
                        continue;
                    }

                    if (value == 10)
                    {
                        if (!lastWasCr)
                            chunk.Append('\n');
                        lastWasCr = false;
                        continue;
                    }

                    lastWasCr = false;
                    if (value >= 32 && value < 127)
                        chunk.Append((char)value);
                }
            }

            string piece = Redact(chunk.ToString(), password);
            allText.Append(piece);
            return piece;
        }

        private static async Task<int> ReadSomeAsync(NetworkStream stream, byte[] buffer, TimeSpan wait, CancellationToken cancellationToken)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(wait);
            try
            {
                return await stream.ReadAsync(buffer, limit.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return -1;
            }
        }

        private static void LogConsoleText(string logArea, string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
                return;
            if (trimmed.Length > 1500)
                trimmed = trimmed[..1500] + "...";
            AppLog.Info(logArea, "Telnet console: " + trimmed.Replace('\n', ' '));
        }

        private static string Redact(string text, string? password)
        {
            if (string.IsNullOrEmpty(password) || text.Length == 0)
                return text;
            return text.Replace(password, "(password)", StringComparison.Ordinal);
        }

        private static Result Fail(string error) => new() { Connected = false, Error = error };
    }
}
