<h1 align="center"><img src="docs/images/qingmu.webp" alt="" width="40" height="40" align="absmiddle"> Qingmu Desk · 清暮桌面</h1>

<p align="center">Group icons in glass cards. Keep lyrics and system stats at the top of your desktop.</p>

<p align="center">
  <img src="docs/images/release.svg" width="470" alt="v5.4.3 · Windows 10 / 11 x64 · GPL-3.0-only · 8 languages">
</p>

<p align="center">
  <strong><a href="https://github.com/Qingmuzhaoxia/QingmuDesk/releases/download/v5.4.3/QingmuDesk-5.4.3-windows-x64.zip">Download for Windows</a></strong>　·　
  <a href="https://github.com/Qingmuzhaoxia/QingmuDesk/releases/tag/v5.4.3">Release &amp; checksums</a>　·　
  <a href="docs/Guide.en.txt">Quick guide</a>　·　
  <a href="README.md">简体中文</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/desktop.jpg">
    <source type="image/webp" srcset="docs/images/desktop.webp">
    <img src="docs/images/desktop.gif" width="100%" alt="Group three folders, preview a wallpaper and expand the island to see lyrics and system load">
  </picture>
</p>
<p align="center"><sub>15-second loop with sample files, lyrics and system readings · <a href="docs/images/desktop.jpg">Still image</a> · <a href="docs/images/desktop.gif">GIF</a></sub></p>

| **Organize icons** | **Dynamic Island** | **Glass tint** |
| :---: | :---: | :---: |
| <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/arrange.jpg"><img src="docs/images/arrange.webp" alt="Organize icons"></picture> | <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/island.jpg"><img src="docs/images/island.webp" alt="Dynamic Island"></picture> | <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/glass.jpg"><img src="docs/images/glass.webp" alt="Glass tint"></picture> |
| Drag an icon and its neighbors slide aside. | Expand for lyrics. Scroll for stats or the clock. | Adjust the glass tint with a slider. |

## Getting started

1. **Extract and run.** Unzip the portable build to a permanent folder you can write to. Run `QingmuDesk.exe` on Windows 10 or 11 x64 with .NET Framework 4.8. The executable is unsigned. Check the ZIP against the [release SHA-256](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/tag/v5.4.3).
2. **Organize your primary display.** Drag a selection box on empty space. Use Ctrl to adjust the selection, then drag the icons into a card. Press Esc to cancel or hold a card title to move the whole card.
3. **Return to Windows.** Choose **Show desktop** under **Cards** to view the original desktop. Closing the Control Center leaves the app in the tray. Click the tray icon to reopen it. Select **Quit Qingmu Desk** to exit and restore native desktop icons.

Before updating, quit the app and keep `layout.xml` and `layout.xml.bak` in their original folder.

## Everyday controls

| Action | How it works |
| --- | --- |
| Preview an image | Hover over an image to enlarge it. Right-click for common actions or Shift + right-click for the extended Windows menu. |
| Reorder the card list | Drag name tabs in the Control Center. Desktop positions and groups stay in place. |
| Control music | Click the island to expand it. Click the top to collapse it. Show three synced lyric lines when expanded or a second row when compact. Hide the timer and progress bar without interrupting lyrics. |
| Check system load | Scroll over the island to switch between music, performance and the clock. Choose CPU, RAM, GPU or download speed. A dash indicates missing GPU data. |
| Adjust the appearance | Open **Appearance** to change tint, corner radius, icon size and language. The app follows Windows and falls back to English. |

Available in 简体中文, 繁體中文, English, Français, Deutsch, Русский, Español and 日本語.

<details>
<summary>Music compatibility and privacy</summary>

Local lyrics take priority. **Online lookup is off by default.** If enabled, the app sends the track title and artist to LRCLIB when local timed lyrics are missing.

Player support varies. NetEase Cloud Music integration can read local library metadata, inspect player controls and temporarily sample the progress strip when timing is unavailable. The sampled image is never stored or uploaded. Unreliable times are hidden. Estimated lyrics may drift after seeking, looping or changing speed. The favorite button currently integrates with NetEase Cloud Music and may briefly restore its minimized window.

[Data handling](docs/PRIVACY.md)

</details>

## Development and feedback

[Build and test](docs/BUILD.md) · [Source for 5.4.3](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/download/v5.4.3/QingmuDesk-5.4.3-source.zip) · [Changelog](CHANGELOG.md) · [Report an issue](https://github.com/Qingmuzhaoxia/QingmuDesk/issues/new/choose)

Include your Windows version, display scaling and steps to reproduce. Hide personal filenames and account details in screenshots.

Code and build scripts are licensed under [GPL-3.0-only](LICENSE), without warranty. Mark changes, retain GPLv3 and provide corresponding source when distributing modified versions.

The personal logo, studio mark, branded icon and intro artwork have [separate terms](BRANDING.md). Local testing, intact redistribution of official builds and screenshots for reviews are allowed. Remove or replace the artwork before publicly distributing modified builds or source. Label forks as unofficial. The default build omits the official icon and intro. Animation code remains GPLv3.

<p align="center"><sub>Qingmu Studio · 清暮工作室</sub></p>
