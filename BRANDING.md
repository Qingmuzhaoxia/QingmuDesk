# 清暮桌面品牌素材使用说明

© 2026 清暮工作室及相应权利人

## 哪些内容适用

本说明适用于作者个人 Logo、清暮工作室标志、含标志的应用图标及工作室开头动画的具体视觉作品。仓库中的原始图形位于 `Branding/QingmuDesk.ico` 和 `Branding/Signature.txt`。截图中的相同标志也适用本说明。

程序源码、构建脚本和通用动画实现（包括 `Source/Tide.cs` 的绘制、插值和过渡逻辑）采用 [GNU GPL 第 3 版](LICENSE)（`GPL-3.0-only`）。代码可以用于制作自己的图标和动画。品牌素材单独授权，未明确授权的权利由相应权利人保留。

## 可以直接做什么

- 下载、运行、在本地编译和测试项目，包括在本地预览带官方素材的版本。
- 保留随附的许可和署名，完整转发未经修改的官方源码包和程序包。转发程序时请同时依照 GPL 提供对应源码。
- 在教程、评测、新闻或问题报告中用截图或录屏如实介绍清暮桌面。可以说明改版基于清暮桌面。

## 公开发布改版

1. 公开分发修改版的源码或程序时，请移除官方素材或换成自己的设计。分发源码时排除 `Branding/`，并检查安装包、程序图标、控制中心、片头和宣传图。介绍原版的截图可以保留，但应标明出处。
2. 运行 `.\tools\Build.ps1` 即可构建不含官方素材的社区版。该模式不依赖 `Branding/`，使用通用图形，不播放工作室片头。详见 [构建说明](https://github.com/Qingmuzhaoxia/QingmuDesk/blob/main/docs/BUILD.md)。
3. 清楚标明改版及其发布者，保留原有版权和许可证声明。不得冒充官方发布、暗示工作室背书或把这些标志用作改版的品牌。

## 单独使用

如需将 Logo、标志、含标志的图标或片头单独用于其他产品、账号、宣传、商品或素材包，请先取得相应权利人的另行许可。可在 [项目 Issues](https://github.com/Qingmuzhaoxia/QingmuDesk/issues) 说明拟使用的素材和用途，请勿公开个人联系方式。提交申请不代表已获许可。

本说明仅规定独立品牌素材的使用范围和品牌标识。它不限制 GPL 对代码授予的使用、修改、商用或再分发权利，也不影响法律允许的其他使用。第三方品牌和素材归各自权利人所有。

---

# Qingmu Desk artwork and branding

© 2026 Qingmu Studio and the respective rights holders

The author's personal logo, Qingmu Studio mark, app icon containing the mark and the specific visual artwork of the studio intro are licensed separately. This includes `Branding/QingmuDesk.ico`, `Branding/Signature.txt` and those marks as depicted in screenshots. The program, build scripts and general rendering and animation code in `Source/Tide.cs` are licensed under [GPL-3.0-only](LICENSE).

- You may run, build and test locally with the official artwork. You may redistribute unmodified official source and binary packages intact with their notices. Provide corresponding source as required by the GPL.
- Screenshots and recordings may identify the original app in reviews, tutorials, reporting and bug reports. You may state the origin of a fork.
- For public distribution of modified source or binaries, remove or replace the official artwork. Omit `Branding/` from modified source distributions. Run `.\tools\Build.ps1` for the default unbranded build. Check the icon, intro, installer and promotional materials. Label the modified version and identify its publisher. Retain copyright and license notices. Do not imply official origin or endorsement.
- Standalone reuse of the logo, marks, branded icon or intro requires separate permission from the rights holder. Send requests through [Issues](https://github.com/Qingmuzhaoxia/QingmuDesk/issues).

All rights in the artwork not expressly granted are reserved. These terms do not restrict GPL rights in the code or rights provided by applicable law. Third-party marks belong to their respective owners.
