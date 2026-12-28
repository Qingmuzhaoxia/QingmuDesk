<h1 align="center"><img src="docs/images/qingmu.webp" alt="" width="40" height="40" align="absmiddle"> 清暮桌面 · Qingmu Desk</h1>

<p align="center">桌面图标收进玻璃卡片，歌词和电脑负载留在屏幕顶端。</p>

<p align="center">
  <img src="docs/images/release.svg" width="470" alt="v5.4.3 · Windows 10 / 11 x64 · GPL-3.0-only · 8 languages">
</p>

<p align="center">
  <strong><a href="https://github.com/Qingmuzhaoxia/QingmuDesk/releases/download/v5.4.3/QingmuDesk-5.4.3-windows-x64.zip">下载 Windows 便携版</a></strong>　·　
  <a href="https://github.com/Qingmuzhaoxia/QingmuDesk/releases/tag/v5.4.3">版本与校验值</a>　·　
  <a href="docs/Guide.zh-CN.txt">使用手册</a>　·　
  <a href="README.en.md">English</a>
</p>

<p align="center">
  <picture>
    <source media="(prefers-reduced-motion: reduce)" srcset="docs/images/desktop.jpg">
    <source type="image/webp" srcset="docs/images/desktop.webp">
    <img src="docs/images/desktop.gif" width="100%" alt="框选三个文件夹拖入卡片，悬停预览壁纸，展开灵动岛查看歌词和系统负载">
  </picture>
</p>
<p align="center"><sub>15 秒循环演示 · 使用示例文件、歌词和性能数据 · <a href="docs/images/desktop.jpg">静态截图</a> · <a href="docs/images/desktop.gif">GIF</a></sub></p>

| **图标收纳** | **灵动岛** | **玻璃外观** |
| :---: | :---: | :---: |
| <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/arrange.jpg"><img src="docs/images/arrange.webp" alt="图标收纳"></picture> | <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/island.jpg"><img src="docs/images/island.webp" alt="灵动岛"></picture> | <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/images/glass.jpg"><img src="docs/images/glass.webp" alt="玻璃外观"></picture> |
| 拖动图标，相邻图标自动让位。 | 展开看歌词，滚轮切换到性能或时钟。 | 拖动滑块，调节卡片底色浓度。 |

## 第一次使用

1. **解压运行**　将便携版完整解压到固定、可写的文件夹，双击 `QingmuDesk.exe`。需要 Windows 10 或 11 x64 和 .NET Framework 4.8。程序暂未签名，可用[发布页的 SHA-256](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/tag/v5.4.3) 核对下载包。
2. **整理主屏**　在空白处拖出选框，按 Ctrl 增减选择，再把图标拖进卡片。按 Esc 可取消拖动。长按卡片标题可移动整张卡片。
3. **查看原桌面**　在「收纳卡片」中点「查看原桌面」。关闭控制中心后程序仍在托盘运行，单击托盘图标可重新打开。点击「退出清暮桌面」可结束运行并恢复 Windows 原生图标。

更新前请先退出程序，保留原目录下的 `layout.xml` 和 `layout.xml.bak`。

## 常用操作

| 想做什么 | 怎么操作 |
| --- | --- |
| 预览图片、打开右键菜单 | 将鼠标悬停在图片上查看大图。右键打开常用命令，Shift + 右键打开 Windows 扩展菜单。 |
| 调整控制中心的列表顺序 | 拖动名称标签排序，桌面卡片的位置和分组保持不变。 |
| 切歌、看歌词 | 单击灵动岛展开，再点顶部收起。展开时可显示三行同步歌词，折叠时可显示第二行。可单独关闭播放时间和进度条。 |
| 查看电脑负载 | 在岛上滚动切换音乐、性能和时钟。可选 CPU、内存、GPU 和下载速度。无可用 GPU 数据时显示短横线。 |
| 换语言或调外观 | 打开「外观与吸附」，调整玻璃底色、圆角和图标大小。默认跟随 Windows 语言，未匹配时使用英语。 |

支持简体中文、繁體中文、English、Français、Deutsch、Русский、Español 和日本語。

<details>
<summary>音乐兼容性与隐私</summary>

优先使用本地歌词。**联网查询默认关闭**。启用后，本地缺少同步歌词时，清暮会把歌名和歌手发送给 LRCLIB。

进度信息由播放器提供。网易云音乐未上报进度时，清暮可能在本机临时分析播放器底部进度条区域，不保存或上传画面。进度不可靠时会隐藏时间数字，拖动进度、循环或变速后歌词估算可能偏移。红心收藏目前针对网易云音乐，播放器最小化时窗口可能短暂出现。

[查看数据与权限说明](docs/PRIVACY.md)

</details>

## 开发与反馈

[构建与测试](docs/BUILD.md) · [5.4.3 对应源码](https://github.com/Qingmuzhaoxia/QingmuDesk/releases/download/v5.4.3/QingmuDesk-5.4.3-source.zip) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/Qingmuzhaoxia/QingmuDesk/issues/new/choose)

反馈时请注明 Windows 版本、显示缩放比例和复现步骤。附图前请遮盖个人文件名和账号信息。

源码和构建脚本采用 [GPL-3.0-only](LICENSE)，按现状提供，不作担保。允许使用、修改和商用。分发改版须标明修改、沿用 GPLv3，并向接收者提供对应源码。

个人 Logo、工作室标志、品牌图标和片头[单独授权](BRANDING.md)。允许本地测试、完整转发官方原版和用截图介绍项目。公开发布改版须移除或替换品牌素材，并标注非官方版本。默认构建不含官方图标和片头，通用动画代码仍适用 GPLv3。

<p align="center"><sub>清暮工作室 · Qingmu Studio</sub></p>
