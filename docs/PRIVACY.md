# 数据与权限说明 · 5.4.3

## 桌面和设置

- 清暮读取当前用户和公共桌面上的项目、图标及坐标，在主屏显示独立布局。整理分组不会移动磁盘文件。菜单中的删除、改名、剪切等 Windows 操作会影响真实文件。
- 美化模式临时隐藏 Windows 图标视图。清暮会启动同一程序的恢复进程，主进程意外退出时尝试恢复图标。正常退出请使用控制中心或托盘里的退出命令。
- 程序目录中的 `layout.xml` 及其备份包含卡片名称、布局、设置和用路径计算的项目标识。`status.txt` 记录运行状态，可能包含播放器名称、图标计数和故障信息。`v3-icons.tmp` 用于恢复桌面。请勿公开上传这些文件。
- 图片缩略图及悬停预览在本机生成。启用开机自启动时，程序会在当前用户的启动目录创建快捷方式。该选项默认关闭。

## 音乐和歌词

| 功能 | 数据如何使用 |
| --- | --- |
| 播放信息 | 通过 Windows 媒体会话读取标题、歌手、封面和进度，也可能读取匹配的播放器窗口标题、安装记录和快捷方式。音柱读取应用音量峰值，不开启麦克风、不录音。 |
| 网易云音乐 | 只读查询本机曲库中的曲目信息、播放记录及收藏元数据。可通过 Windows 辅助功能识别播放栏和红心状态。点击播放或收藏按钮会向对应的播放器发送操作，收藏变化可能由播放器同步到账户。点击红心时可能在后台短暂恢复已最小化的网易云窗口，以便播放器接受操作。 |
| 进度校准 | 当 Windows 没有上报位置时，清暮会尝试读取网易云的进度控件，或在本机临时分析播放器窗口底部进度条所在窄区域。不会保存或上传图像。播放器未最小化但被其他窗口覆盖时也可能进行校准。 |
| 本地歌词 | 查找程序旁的 Lyrics 文件夹、用户音乐目录及其 Lyrics 和 CloudMusic 子目录中的匹配 LRC 文件。 |
| 联网歌词 | 默认关闭。开启后，若本地无匹配结果，向 `https://lrclib.net/api/search` 发送歌名及歌手，时长在本机比对。请求不包含音频、账号、桌面文件或画面。访问第三方服务时对方可获得请求的网络信息。在「灵动岛 → 音乐」关闭联网查询可停止后续查询。 |

关闭「显示灵动岛」会停止后续常规媒体轮询。关闭时间显示后仍可用进度同步歌词。同时关闭时间显示和两项歌词显示后，停止后续进度条采样。空格快捷键只处理清暮自身接收的空闲键盘事件。可在音乐设置关闭。

## English

Desktop layout, card names and path-derived item identifiers stay in the app directory. Avoid sharing local configuration or status files. Desktop styling temporarily hides Windows icons and uses a second process for recovery. The app processes thumbnails locally and only creates a startup shortcut when enabled.

The music module can read player metadata, audio peaks and NetEase library history and favorites. It can inspect NetEase playback controls and sample the bottom progress strip in memory, including when another window covers the player. Turning off the timer keeps lyric sync available. Turning off the timer and both lyric views stops progress strip sampling. No screen images or audio recordings are stored or uploaded. Pressing the favorite button can temporarily restore a minimized NetEase window and affect the signed-in account through the player. Optional LRCLIB queries send the title and artist if local lyrics are missing. Online queries are disabled by default.
