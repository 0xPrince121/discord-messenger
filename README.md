<div align="center">

# Discord Messenger

**A lightweight Windows desktop app for sending Discord messages & images with a bot token.**

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%20x64-0078D6?style=flat&logo=windows&logoColor=white)](#)
[![UI](https://img.shields.io/badge/UI-WinForms-2D2D2D?style=flat)](#)
[![API](https://img.shields.io/badge/Discord-API%20v10-5865F2?style=flat&logo=discord&logoColor=white)](https://discord.com/developers/docs/intro)
[![License](https://img.shields.io/badge/License-MIT-green?style=flat)](#license)

</div>

---

## About

**Discord Messenger** is a simple Windows tool built for fast Discord posting through a bot account.

It supports text + image sending, section-based uploads, message editing, and local history — packed into a clean WinForms UI and a single-file EXE publish setup.

## Features

- 💬 **Send messages** to any channel your bot can access
- 🖼️ **Image uploads** with 4 sections (up to 40 images per section)
- 🔢 **Natural file sorting** (`2.png` comes before `10.png`)
- 📦 **Ordered delivery** (Section 1 → 2 → 3 → 4)
- 🧩 **Auto-split uploads** (10 files per Discord message limit)
- ⏳ **Rate limit handling** (wait/retry on HTTP `429`)
- ♻️ **Retry-safe sending** (sent sections clear, remaining sections stay)
- ✏️ **Edit messages** by Channel ID + Message ID
- 🕘 **Local history** for sent/edited actions

## Tech Stack

```text
C#  •  .NET 10  •  WinForms  •  Discord REST API v10
```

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

## Quick Start

### Requirements

- Windows 10/11 (x64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022 (recommended)
- A Discord Bot Token

### Run in development

```powershell
dotnet run --project .\DiscordMessenger.csproj
```

## Build a Single EXE

### Visual Studio (Recommended)

1. Open `DiscordMessenger.csproj`
2. Set config to **Release**
3. Right-click project → **Publish...**
4. Select profile: **`StandaloneWinX64`**
5. Click **Publish**

✅ Output:

```text
bin\Publish\DiscordMessenger.exe
```

### CLI

```powershell
dotnet publish -c Release -p:PublishProfile=StandaloneWinX64
```

## Usage

1. Set your bot token in `Services/TokenStore.cs` (`BuiltInToken`) before building (for private/local use), or use your own secure token flow.
2. Build/publish the app.
3. Open the app.
4. Enter the target **Channel ID**.
5. Write a message (optional).
6. Add images to sections.
7. Click **Send**.

### Edit an existing bot message

- Enter **Channel ID** + **Message ID**
- Click **Load**
- Edit content
- Click **Update message**

## Security

- Do **not** commit bot tokens to source control.
- Token is stored locally using Windows DPAPI (`CurrentUser`).
- Keep `BuiltInToken` empty in `Services/TokenStore.cs` for public repos.
- If a token leaks, reset it immediately from the Discord Developer Portal.

## Roadmap (Ideas)

- [ ] Drag & drop image support
- [ ] Better message history filters
- [ ] Dark mode polish
- [ ] Multi-channel presets

## Author

<div align="left">

**0xPrince121**  
GitHub: [github.com/0xPrince121](https://github.com/0xPrince121)

</div>

## License

This project is available under the **MIT License** (add a `LICENSE` file if you want to publish it formally).

---

<div align="center">
  <sub>Built for practical Discord workflows.</sub>
</div>

