# Discord Messenger

A small Windows app I made to send messages and images to a Discord channel using a bot token.

## What it can do

- Send a text message to a channel
- Send images in 4 sections (up to 40 images per section)
- Browse/Clear images per section
- Auto-sorts picked images by file name (so `2.png` comes before `10.png`)
- Sends sections in order (1 → 2 → 3 → 4)
- If a section has more than 10 images, it splits them automatically (Discord limit is 10 files per message)
- Shows status/progress and waits if Discord rate-limits (429)
- If sending fails, already-sent sections are cleared and the rest stay so you can retry
- Load/edit a bot message by Channel ID + Message ID
- Saves local history

## Token / safety

- Do **not** hardcode your token in public code.
- The app can save the token locally using Windows DPAPI (CurrentUser) in AppData.
- For development/public repo use, keep `BuiltInToken` empty in `Services/TokenStore.cs`.

If you accidentally leak a bot token, reset it in Discord Developer Portal.

## Build (Visual Studio)

1. Open `DiscordMessenger.csproj` in Visual Studio 2022.
2. Select **Release**.
3. Right-click project → **Publish...**
4. Choose profile **StandaloneWinX64**
5. Click **Publish**

Output:

`bin\Publish\DiscordMessenger.exe`

## Build (CLI)

```powershell
dotnet publish -c Release -p:PublishProfile=StandaloneWinX64
```

## Project structure

```text
DiscordMessenger/
  DiscordMessenger.csproj
  Program.cs
  MainForm.cs
  MainForm.Ui.cs
  MainForm.Helpers.cs
  MainForm.Actions.cs
  icon.ico
  Models/
    HistoryEntry.cs
  Services/
    DiscordApiService.cs
    HistoryStore.cs
    NaturalFileNameComparer.cs
    TokenStore.cs
  Properties/
    PublishProfiles/
      StandaloneWinX64.pubxml
```

## Notes

- Built with C# / .NET 10 / WinForms
- Uses Discord REST API v10
- Windows only

## Dev

- https://github.com/0xPrince121

