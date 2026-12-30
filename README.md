# Discord Messenger

A lightweight Windows desktop app for sending messages and images to Discord channels using a bot token.

> Built with C# (.NET 10, WinForms) • Windows x64

## Overview

Discord Messenger is a simple desktop tool for posting text and images to a Discord channel through the Discord Bot API.  
It’s focused on a clean workflow: pick a channel, write a message, attach images, send.

## Features

- **Message sending** — Send text messages to any channel your bot can access
- **Image uploads** — 4 image sections, up to 40 images per section
- **Smart ordering** — Files are sorted naturally (`2.png` before `10.png`)
- **Section-based sending** — Sends sections in order: `1 → 2 → 3 → 4`
- **Discord-safe batching** — Automatically splits uploads into chunks of 10 files per message (Discord limit)
- **Rate limit handling** — Waits and retries when Discord returns `429`
- **Retry-friendly flow** — If a send fails, already-sent sections are cleared and remaining sections stay queued
- **Message editing** — Load and update an existing bot message by Channel ID + Message ID
- **Local history** — Keeps a local record of sent/edited messages

## Tech Stack

- **Language:** C#
- **Framework:** .NET 10 (`net10.0-windows`)
- **UI:** Windows Forms (WinForms)
- **API:** Discord REST API v10

## Project Structure

```text
DiscordMessenger/
├── DiscordMessenger.csproj
├── Program.cs
├── MainForm.cs
├── MainForm.Ui.cs
├── MainForm.Helpers.cs
├── MainForm.Actions.cs
├── icon.ico
├── Models/
│   └── HistoryEntry.cs
├── Services/
│   ├── DiscordApiService.cs
│   ├── HistoryStore.cs
│   ├── NaturalFileNameComparer.cs
│   └── TokenStore.cs
└── Properties/
    └── PublishProfiles/
        └── StandaloneWinX64.pubxml
```

## Getting Started

### Prerequisites

- Windows 10/11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022 (recommended) or VS Code
- A Discord bot token

### Run locally

```powershell
dotnet run --project .\DiscordMessenger.csproj
```

## Build / Publish (Single EXE)

This project is configured to publish as a **self-contained single-file EXE** for Windows x64.

### Option 1: Visual Studio

1. Open `DiscordMessenger.csproj`
2. Set configuration to **Release**
3. Right-click the project → **Publish...**
4. Select profile **`StandaloneWinX64`**
5. Click **Publish**

Output:

```text
bin\Publish\DiscordMessenger.exe
```

### Option 2: CLI

```powershell
dotnet publish -c Release -p:PublishProfile=StandaloneWinX64
```

## Usage

1. Launch the app
2. Enter your **Bot Token** and save it
3. Enter the target **Channel ID**
4. Write a message (optional)
5. Add images to one or more sections
6. Click **Send**

### Editing a message

1. Enter Channel ID + Message ID
2. Click **Load**
3. Update the text
4. Click **Update message**

## Security Notes

- **Never commit your bot token** to GitHub.
- The app stores the token locally using Windows DPAPI (`CurrentUser`) in AppData.
- `BuiltInToken` in `Services/TokenStore.cs` should remain empty for public builds/repos.
- If a token is exposed, regenerate it immediately in the Discord Developer Portal.

## Notes

- This app uses the Discord bot API (not a user/self-bot flow).
- Your bot must have permission to view/send messages (and attach files) in the target channel.

## Author

**0xPrince121**  
GitHub: https://github.com/0xPrince121
