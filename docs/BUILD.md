# 从源码构建 · Build from source

## 环境

- 64 位 Windows 10 或 Windows 11，使用 PowerShell 7。运行桌面集成测试时需要可用的图形桌面和资源管理器。
- .NET Framework 4.8 Developer Pack，包含引用程序集和 .NET Framework SDK 的 x64 TlbImp。
- Windows 10 或 11 SDK，包含 UnionMetadata 目录中的 Windows.winmd。编译脚本按 Windows SDK 默认安装位置查找。
- 仅扩展测试需要 Python 3 和标准库 sqlite3。应用本身不依赖 Python。

## 编译和测试

在仓库根目录运行以下命令。

```powershell
.\tools\Build.ps1
.\tools\Test.ps1
```

默认编译社区版，使用通用图形，隐藏工作室片头并标明非官方。此构建无需 `Branding/`。公开发布改版时，请移除或替换官方素材并遵守[品牌说明](../BRANDING.md)。

如需在本地复现官方发行版，请在仓库根目录运行 `.\tools\Build.ps1 -OfficialBranding`，再运行相同的测试、打包命令。此选项嵌入 `Branding/QingmuDesk.ico` 和 `Branding/Signature.txt`。两种模式使用各自的编译目录，共用输出位置，最后一次构建决定打包内容。成品在 `out/bin/QingmuDesk.exe`。本地测试会把 EXE 复制到单独的测试目录，不会加载该目录外的清暮布局。常规测试检查图标、卡片、拖动跟随、语言和动画。

```powershell
.\tools\Test.ps1 -Extended
.\tools\Package.ps1
```

扩展测试另外检查模拟播放栏、歌词、收藏和系统右键菜单。它生成虚构的 sqlite 曲库和临时静音 WAV，并使用示例截图测试缩略图。部分集成测试会读取本机播放器安装信息及 Windows 菜单，输出可能包含本机应用名称。不要将 `out` 目录直接上传。如播放测试报错，可在较短的本地路径重试，并确认 Windows 音频输出可用。

打包脚本只收录 EXE、两份使用说明、隐私说明、GPL 正文和品牌使用说明，输出到 `dist`。后续发布新版本时请同步更新程序显示版本、网络请求标识、文档和打包脚本。不要直接压缩运行目录。

## 代码入口

| 文件 | 职责 |
| --- | --- |
| `Source/Main.cs` 和 `Source/Core.cs` | 启动、单实例、刷新、退出、自检 |
| `Source/Config.cs` 和 `Source/Studio.cs` | 配置读写与控制中心 |
| `Source/CardOrder.cs` 和 `Source/Arrange.cs` | 标签排序和桌面拖动布局 |
| `Source/Island.cs` 和 `Source/Modules.cs` | 灵动岛视图及设置 |
| `Source/Playback.cs`、`Source/SeekBar.cs` 和 `Source/Lyrics.cs` | 播放器、时间校准与同步歌词 |
| `Source/Language.cs` 和 `Source/Languages.txt` | 界面语言和资源 |

## English

Use PowerShell 7 on x64 Windows with the .NET Framework 4.8 Developer Pack, x64 TlbImp and Windows SDK installed in their default locations. Run the commands above from the repository root. The extended tests require Python 3 with sqlite3 and an interactive Windows desktop. Binaries go to `out/bin` and the portable ZIP goes to `dist`. The default build excludes official artwork. To reproduce the official release locally, run `.\tools\Build.ps1 -OfficialBranding` before testing and packaging. Both modes write to the same output path. See [branding terms](../BRANDING.md) before distributing a fork. Do not include test output, desktop data or local media in a release.
