# Qingmu Desk · 清暮桌面

Group icons into glass cards on your primary Windows desktop. Use the island at the top of the screen to control music, read synced lyrics or check system load. Quit the app to restore the Windows icon view.

**[Download for Windows x64](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/download/v5.4.2/QingmuDesk-5.4.2-windows-x64.zip)** · [Release notes and checksums](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/tag/v5.4.2) · [简体中文](README.md)

![Qingmu Desk appearance settings in English](docs/images/appearance-en.png)

## Getting started

Extract the portable ZIP to a permanent folder you can write to. Run `QingmuDesk.exe` on Windows 10 or 11 x64 with .NET Framework 4.8. The executable is unsigned. The release includes a SHA-256 checksum.

- Drag icons into cards. Select several by dragging a rectangle on empty space. Hold a card title to move the card. Drag name tabs in the Control Center to reorder the list without moving the cards on the desktop.
- Scroll over the island to switch between music, performance and clock. Click to expand and click the top again to collapse.
- The interface follows the Windows display language, using English when no supported language matches. Choose from eight languages under **Appearance → Language**.
- Close the Control Center to keep the app running in the tray. Click the tray icon to reopen it. Use **Quit Qingmu Desk** to restore Windows icons. Before updating, quit and keep `layout.xml` and `layout.xml.bak` in place.

## Music and data

Online lyric search is off by default. When enabled and local timed lyrics are unavailable, the app sends the track title and artist to LRCLIB. NetEase Cloud Music integration can read local library metadata, inspect player controls and temporarily sample the progress strip in the player window. The image is neither saved nor uploaded. The player and its theme determine which controls and timing data are available. Unreliable time values are hidden. Estimated lyric timing can drift after seeking.

[Quick guide](docs/Guide.en.txt) · [Data handling](docs/PRIVACY.md) · [Build and test](docs/BUILD.md) · [Report an issue](https://github.com/Qingmuzhaoxia/QingmuDesk/issues/new/choose)

Made by Qingmu Studio
