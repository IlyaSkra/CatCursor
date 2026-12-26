# CatCursor 5.4

[Русский](README.md) · **English**

I made a cat that follows your mouse, pounces on the pointer and falls asleep at the edge of the screen. Six more pets are waiting on the windowsill.

## Download

| System | File | Requirements |
| --- | --- | --- |
| Windows x64 | [Installer · 6.4 MB](https://github.com/IlyaSkra/CatCursor/raw/refs/heads/main/downloads/CatCursor-5.4-Windows-Lite.exe) | [.NET Desktop Runtime 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0) and [WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) |
| Linux Mint / Ubuntu | [Debian package](https://github.com/IlyaSkra/CatCursor/raw/refs/heads/main/downloads/CatCursor-5.4-Linux.deb) | A composited X11 session. Wayland is not supported yet |
| macOS 13+ | [App in ZIP](https://github.com/IlyaSkra/CatCursor/raw/refs/heads/main/downloads/CatCursor-5.4-macOS.zip) | Unzip and drag CatCursor.app to Applications |

I checked the build and package contents. I haven't run these apps. The Linux and Mac builds are previews. The Windows installer and Mac app are unsigned. macOS may block the app.

If you used the Windows installer before, uninstall the previous version in Settings first. Pet names and outfits are kept. Linux and macOS keep your system pointer.

## What I changed

- Added English and Russian. The app follows your system language by default. You can override it in **Settings → Language**.
- Added a pet opacity slider and a separate switch for paw sounds. You can keep meows and purring on.
- Reduced redraws while resting. On Windows I also stopped sending PNG frames while the settings window hides the pet.
- Since 5.2 I've added three personalities, dragging, a hunting pounce and naps by the taskbar.

## How to play

Hold **Shift** and stroke your pet's back. Hold **Shift** and drag with the left mouse button to move your pet. In Hunter mode, move the mouse across the screen and stop for a second.

On Windows, closing the window sends the app to the system tray. Right-click the tray icon and choose **Quit** to exit. On Linux and Mac, minimize the window to keep your pet visible. Closing the window quits the app.

[Release notes](CHANGELOG.md) · [Build from source](BUILD.md) · [Cursor credits](CursorArt/SOURCES.md) · [Report a problem](https://github.com/IlyaSkra/CatCursor/issues/new)
