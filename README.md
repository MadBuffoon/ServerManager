# Server Manager

A small Windows app that starts, stops, and SteamCMD-updates a game server.

SteamCMD installs the game into a `Server` folder next to `ServerManager.exe`. That is intentional.

## Build

From the `ServerManager` folder, on Windows:

```
dotnet build -c Release
```

The app is `bin\Release\net8.0-windows\ServerManager.exe`.

On Linux or macOS the same project builds with:

```
dotnet build -c Release -p:EnableWindowsTargeting=true
```

It still only runs on Windows.

## Publish one exe

The computers this runs on already have .NET 8, so the normal publish is small. It needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0).

From the `ServerManager` folder:

```
dotnet publish -c Release -p:PublishProfile=SingleFile
```

That writes one file here (next to the project, not under `bin`):

```
publish\ServerManager.exe
```

That folder should contain the exe and no loose DLLs or `.pdb` next to it. Copy `steamcmd.exe` and your `ServerManager_config.json` into the same folder as the published exe when you move it. The game files still go in `Server` beside the exe.

For a PC that does not have .NET 8 installed, publish a bigger self-contained file (the runtime is packed inside and compressed):

```
dotnet publish -c Release -p:PublishProfile=SingleFileSelfContained
```

That writes:

```
publish-selfcontained\ServerManager.exe
```

Trimming is off. WinForms does not support it.

`publish\` and `publish-selfcontained\` are build output. They are not committed.

## For bots and scripts

The window can stay open on the server PC. Scripts on that same PC can check it and control it. Stop and restart kick players off the game server.

Three ways, from simplest to most flexible:

### Status file

Next to `ServerManager.exe`, `ServerManager_status.json` is rewritten when the state changes, and about every 10 seconds. The write uses a temp file and then replaces the real file, so a reader does not see a half-written file.

```powershell
Get-Content .\ServerManager_status.json -Raw | ConvertFrom-Json
```

`state` is one of `Running`, `Stopped`, `Updating`, `Restarting`, `Starting`. `lastUpdateResult` is `success`, `failed`, `skipped`, `cancelled`, or null if no update has been tried this session.

`ServerManager_log.txt` is always written. Each line looks like `2026-12-16 14:03:01.234 [INFO] [Server] Started PID 1200.` Levels are INFO, WARN, ERROR, and DEBUG. The on-screen log shows the same lines and leaves DEBUG in the file only. When Server Manager starts, the previous log is renamed to `ServerManager_log.prev.txt` (one copy, so a crash from the last run is still there) and a new file is started. The Logging checkbox cannot turn this off. `EnableLogging` is still saved so old config files load, and it is ignored.

### Local HTTP API

Off until you set a port. In Settings, set API port to `8790` (0 means off). Optional API token: if you set one, every request must send the header `X-Api-Token`.

The listener binds only to `127.0.0.1`. It does not listen on the network. On Windows, `http://127.0.0.1:port/` does not need an administrator URL reservation. A prefix like `http://+:port/` would, and it would also accept connections from other computers, so this app never uses that. Use `127.0.0.1` in scripts, not `localhost`, because localhost can resolve to IPv6 and miss this listener.

No token (anyone logged on to this PC can call it):

```powershell
Invoke-RestMethod http://127.0.0.1:8790/status
Invoke-RestMethod "http://127.0.0.1:8790/log?lines=100"
Invoke-RestMethod http://127.0.0.1:8790/start -Method Post
Invoke-RestMethod http://127.0.0.1:8790/stop -Method Post
Invoke-RestMethod http://127.0.0.1:8790/restart -Method Post
Invoke-RestMethod http://127.0.0.1:8790/update -Method Post
Invoke-RestMethod "http://127.0.0.1:8790/autorestart?enabled=true" -Method Post
Invoke-RestMethod "http://127.0.0.1:8790/console?command=saveworld" -Method Post
```

With a token:

```powershell
$headers = @{ "X-Api-Token" = "your-token" }
Invoke-RestMethod http://127.0.0.1:8790/status -Headers $headers
```

Each response is JSON: `ok`, `message`, and `status` (the same object as the status file). `/log` also includes `lines`. `/console` also includes `reply`, the text the game console sent back. Command failures still return HTTP 200 with `ok: false`, so PowerShell can read the message. A bad or missing token returns HTTP 401. Ask the person running the server before you call stop or restart.

These commands use the same start, stop, and update code as the buttons. Update from the API does not show the "players may be online" question, because the script already asked for the update. If the server was running, it is stopped, updated, and started again.

### Command line

With the window already open:

```powershell
.\ServerManager.exe --status
.\ServerManager.exe --start
.\ServerManager.exe --stop
.\ServerManager.exe --restart
.\ServerManager.exe --update
.\ServerManager.exe --console saveworld
```

The exe is a Windows app, so it attaches to the PowerShell console to print the JSON. Exit code 0 means `ok` is true. Exit code 1 means it failed, or Server Manager is not running in that folder. If the console text does not show up, read `ServerManager_status.json` or call the HTTP API instead.

`--stop` and `--restart` kick players. Ask the person running the server before you send either one. `--console` only sends a command, such as a save, and does not stop the game. `--restart` stops the server, waits the restart delay from Settings, then starts it. The flags talk to the open window through a named pipe, so they work even when the HTTP port is 0. Running `ServerManager.exe` with no arguments opens the window, as before. A second window from the same folder is still refused.

## Telnet shutdown

This is off until you turn it on. It is for a game that has a telnet console, not for one particular game. When it is on, Stop, Update (when the server is running), Restart, and the same actions from the command line or the HTTP API connect to that console first. They send the commands you listed, then the shutdown command, and wait for the process to exit. The window stays usable during the wait. If telnet cannot connect, or the process is still there when the wait ends, Server Manager falls back to closing the window and, if needed, killing the process tree.

A crash still uses Auto Restart. A stop you asked for does not.

For a 7 Days to Die dedicated server whose telnet console is passwordless on this PC, use:

- Telnet shutdown: ticked
- Telnet host: `127.0.0.1`
- Port: `8081`
- Telnet password: leave empty (the box hides whatever you type)
- Commands before shutdown: `saveworld` on its own line
- Shutdown command: `shutdown`
- Wait for exit: `60` seconds (raise this if the world is large)

`Test connection` connects and shows the banner. It does not send `shutdown`.

The password is stored in the config file and is not written to the log. New config keys, all optional for old files:

- `TelnetEnabled` (false)
- `TelnetHost` (`127.0.0.1`)
- `TelnetPort` (`8081`)
- `TelnetPassword` (empty)
- `TelnetCommands` (empty list)
- `TelnetShutdownCommand` (`shutdown`)
- `TelnetShutdownWaitSeconds` (`60`)
- `TelnetPlayersCommand` (empty; optional command for `--players` on a telnet game)

## Palworld REST shutdown

Choose **Palworld REST API** as the shutdown method. Stop, Update of a running server, Restart, and the same actions from the command line or HTTP API then:

1. `POST /save`
2. `POST /shutdown` with your warning seconds and message
3. Wait for `PalServer.exe` and the child `PalServer-Win64-Shipping-Cmd.exe` to exit
4. If they are still running, `POST /stop`, then the old window close and process-tree kill

A stop you asked for does not auto-restart. The window stays usable while it waits.

Turn the API on in `Pal\Saved\Config\WindowsServer\PalWorldSettings.ini`, inside `OptionSettings=(...)`:

`RESTAPIEnabled=True,RESTAPIPort=8212`

Restart the game server after that change. If it is still `False`, Server Manager says so instead of a vague connection error. The user name is always `admin`. The password is the server's `AdminPassword`.

Leave **Read Palworld port and password from ini** ticked so the password stays in the ini and is not copied into `ServerManager_config.json`. Host stays `127.0.0.1`. Port `8212` is the usual one. Shutdown warning defaults to 15 seconds (that number is sent as `waittime`). Server Manager then waits that long plus 60 seconds for both processes to exit. The warning message is broadcast to players.

`Test Palworld API` calls `GET /info`.

`--players` and `GET /players` return who is online, so a bot can check before it asks you to stop. `--console hello` on Palworld sends that text with `POST /announce`. On a telnet game, `--console` is still a telnet command, and `--players` uses **Telnet players command** if you set one.

New config keys:

- `ShutdownMethod` (`None`, `Telnet`, or `Palworld`)
- `PalworldHost` (`127.0.0.1`)
- `PalworldPort` (`8212`)
- `PalworldAdminPassword` (empty when reading from the ini)
- `PalworldReadFromIni` (true)
- `PalworldShutdownWaitSeconds` (`15`)
- `PalworldShutdownMessage` (`Server is shutting down.`)
