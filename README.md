<p align="center">
  <img src="Images/logo-animated.svg" alt="Claudestrap" width="120">
</p>

<h1 align="center">Claudestrap</h1>

<p align="center">
  A Roblox launcher for Windows and Mac with account switching, mods and its own settings.
</p>

<p align="center">
  <a href="https://github.com/Snipez-Dev/Claudestrap/releases/latest"><b>Download for Windows</b></a> ·
  <a href="https://github.com/Snipez-Dev/Claudestrap/releases/tag/mac-v1.1.0"><b>Download for Mac</b></a> ·
  <a href="Windows/CHANGELOG.md">Changelog</a> ·
  <a href="https://github.com/Snipez-Dev/Claudestrap/issues">Report a problem</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Images/app-dark.png">
    <img src="Images/app-light.png" alt="Launch menu and settings of Claudestrap" width="820">
  </picture>
</p>

Claudestrap replaces the normal Roblox launcher. It installs and updates Roblox, applies your
settings and mods, signs in the account you picked and starts the game. It is a fork of
[Bloxstrap](https://github.com/bloxstraplabs/bloxstrap).


## Install

You need Windows 10 or 11 (64-bit). .NET is included. For the Mac, see [below](#mac).

1. Download `Claudestrap.exe` from the [latest release](https://github.com/Snipez-Dev/Claudestrap/releases/latest).
2. Run it and follow the setup.
3. Start Roblox through Claudestrap, or press Play on the Roblox website as usual.

The app is not code-signed, so SmartScreen may warn you on the first start. Click
**More info → Run anyway**, or build it yourself.

Claudestrap checks for a new version on start and asks before it installs one. You can turn the
check off in the settings. A new release can take about five minutes to show up there.

## What it does

- **Accounts:** save several Roblox accounts and pick one in the launch menu. You sign in on the real Roblox page. Accounts that are logged out, warned or banned are marked in the list.
- **Several clients:** run more than one Roblox client at the same time.
- **Mods:** custom cursors, death sound, font, skybox, emoji and your own files in the mods folder.
- **Overlays:** crosshair, clock, monitor refresh counter and screen brightness on top of the game.
- **Discord status:** show the game you are playing, with an optional join button.
- **Server browser and history:** find a server by player count, ping or region, or go back to an earlier one.
- **Your own programs:** start them together with Roblox and close them with it.
- **Themes:** dark, light and colored themes, adjustable corner roundness, and your own launch window.
- **Studio:** installs and starts Roblox Studio too, separate from the player.
- **Executor Sync:** keeps Roblox on the version your executor supports. Off by default. You can switch it in the launch menu, where you also see which executors support the newest Roblox version. Claudestrap contains no executor.

## Mac

The Mac app is a separate program with the same look. You need a Mac with Apple silicon (M1 or newer) and
macOS 14 or newer.

1. Download `Claudestrap-Mac.dmg` from the [Mac release](https://github.com/Snipez-Dev/Claudestrap/releases/tag/mac-v1.1.0).
2. Open it and drag Claudestrap into Applications.
3. Open Claudestrap. macOS blocks it the first time, because the app is not registered with Apple.
4. Open **System Settings → Privacy & Security**, scroll down and click **Open Anyway**.

The Mac version is still new, so expect a few rough edges, above all when switching accounts. Please
[report](https://github.com/Snipez-Dev/Claudestrap/issues) what does not work.

| | Windows | Mac |
| --- | :---: | :---: |
| Install, update and start Roblox and Studio | yes | yes |
| Save and switch accounts | yes | yes |
| Mods, cursors, sounds, fonts and emoji | yes | yes |
| FastFlags and Roblox's own settings | yes | yes |
| Server browser and history | yes | yes |
| Discord status | yes | yes |
| Your own programs | yes | yes |
| Executor Sync | yes | yes, with the executors for the Mac |
| Several clients at the same time | yes | no |
| Overlays | yes | no |
| Skybox and custom launch windows | yes | no |
| Save games as shortcuts | yes | yes |
| Anime window with ad blocker | yes | no |
| Updates | installs them itself | installs them with one click |

It installs its own copy of Roblox and leaves the one in your Applications folder alone.

## FastFlags

Since September 2025 Roblox only accepts FastFlags from
[its own allowlist](https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569)
and ignores the rest. Claudestrap cannot change that. Options marked with `*` in the app are not on
the published list and most likely do nothing.

These still work according to that list: texture quality, anti-aliasing, grass distance, mesh
detail, shadows, gray sky, display scaling, graphics quality and the rendering API.

## Questions

**Can I get banned for it?**
Claudestrap does not inject anything into Roblox and does not touch the anti-cheat. What you add
yourself, such as mods or other tools, is your own risk.

**Where are my logins stored?**
Only on your computer. Windows encrypts them with DPAPI for your user, the Mac app with a key in your
keychain. They are sent to Roblox when you start an account, and to nobody else.

**Roblox does not start or looks broken.**
Press **Diagnose** in the launch menu. That starts Roblox without mods and FastFlags. If it helps, one of your mods or flags is the cause. You can also turn on **Force Roblox reinstallation**
in the settings. If nothing helps,
[open an issue](https://github.com/Snipez-Dev/Claudestrap/issues) and attach the newest file from
`%LOCALAPPDATA%\Claudestrap\Logs`. On the Mac, use **Export** on the Help page.

## Build

The repository has two separate apps with their own version numbers:

| Folder | What it is |
| --- | --- |
| [`Windows`](Windows/) | The Windows app (WPF), its tests, scripts and docs. Version in `Windows/version.txt`. |
| [`Mac`](Mac/) | The Mac app (Avalonia). Version in `Mac/version.txt`. It uses a few files from `Windows/src`. |

Do not move or change the `version.txt` next to this file. Windows versions up to 1.4.1 look for updates
there. It stays at 1.4.2, the first version that reads `Windows/version.txt`, so the release `v1.4.2`
has to stay online too. `supportersdata7.json` is also read by installed copies.

Windows releases use the tag `v1.2.3`. Mac releases use `mac-v1.2.3` and must not be marked as the
latest release, because very old Windows versions download whatever is marked as latest.

You need the .NET SDK version from [`global.json`](global.json).

**Windows**

```sh
git clone https://github.com/Snipez-Dev/Claudestrap.git
cd Claudestrap/Windows
dotnet test tests/Claudestrap.Tests.csproj -c Release
dotnet publish src/Claudestrap.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish
```

On Linux add `-p:EnableWindowsTargeting=true` to the publish command. Three tests need Windows.

Your own builds are not overwritten by the updater. More about that is in
[`Windows/docs/net10-and-update-methods.md`](Windows/docs/net10-and-update-methods.md).

**Mac** (`bundle.sh` has to run on a Mac)

```sh
cd Claudestrap/Mac
dotnet publish src/Claudestrap.Mac.csproj -c Release -r osx-arm64 --self-contained -o publish
bash package/bundle.sh publish Claudestrap.app
```

## License

MIT, see [`LICENSE`](LICENSE). The bundled [`wpfui`](Windows/wpfui/) library has its own
[MIT license](Windows/wpfui/LICENSE).
