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
