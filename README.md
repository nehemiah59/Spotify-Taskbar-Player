# Spotify Taskbar Player

A small Windows WPF player that lets you control Spotify while using other apps.

## Features

- Shows the current track, artist, and album art
- Previous, play/pause, and next controls
- Playback controls in the taskbar preview
- Starts a background watcher when you sign in to Windows and shows the player when Spotify is running

## Keyboard shortcuts

| Shortcut | Action |
|---|---|
| Ctrl + Shift + F9 | Previous track |
| Ctrl + Shift + F10 | Play or pause |
| Ctrl + Shift + F11 | Next track |

If a shortcut cannot be registered, another running copy of the player or another app may already be using it.

## Install

Download `SpotifyTaskbarPlayerSetup.exe` from **Releases** and run it. Leave the startup option checked if you want the background watcher to start when you sign in.

The watcher waits for Spotify and shows the player when Spotify is running.

## Requirements

- 64-bit Windows
- Spotify desktop app

The installer includes the .NET runtime, so you don’t need to install it separately.

## Build from source

From the repository root:

```powershell
dotnet run --project SpotifyTaskbarPlayer/SpotifyTaskbarPlayer.csproj
