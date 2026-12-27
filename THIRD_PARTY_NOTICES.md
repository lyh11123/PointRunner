# 第三方代码与版权说明 · Third-party notices

**PointRunner · 多点连点器 | Windows v1.0.0 · Android 0.1.0**

Copyright (c) 2026 lyh11123 · [MIT](LICENSE) · [中文说明](LICENSE.zh-CN.md)

## Windows 审查范围 / Windows scope

本次检查了发布源码中的 C#、XAML、清单、图标生成代码、测试、构建脚本、工作流和发行包清单。项目在 OpenAI Codex 辅助下开发。根据开发记录和本次检查，未发现从第三方仓库或文章直接复制或改写后纳入发行包的实现代码，也没有随包分发的第三方 DLL 或 NuGet 包。此结论限于可核对的项目记录与文件。

The review covers the released C#, XAML, manifest, icon generator, tests, build scripts, workflow, and package inventory. The project was developed with assistance from OpenAI Codex. The available development record and file review identified no third-party implementation copied or adapted into the distribution from an external repository or article. The archive includes no third-party DLLs or NuGet packages.

## 来源与使用范围 / Sources and usage

| 来源 / Source | 项目中的用途 / Use | 许可和分发 / License and distribution |
|---|---|---|
| [Windows SDK / Win32](https://learn.microsoft.com/windows/win32/api/) · Microsoft | [WindowTarget.cs](src/WindowTarget.cs)、[Engine.cs](src/Engine.cs)、[Main.cs](src/Main.cs)、[RunFeedback.cs](src/RunFeedback.cs) 及测试中的本机函数签名、结构字段、消息编号和标志值与公开接口相对应。具体接口见[技术参考](docs/REFERENCES.md)。 The C# interop declarations, structure layouts, message IDs, and flags follow the published Windows interfaces. | 调用系统 API，不分发 SDK、头文件或系统库。 The SDK, header files, and system libraries are not redistributed. |
| [.NET Framework](https://learn.microsoft.com/dotnet/framework/) · [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/) · [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/) · Microsoft | 运行界面、绘制图标、管理 XML 和测试窗口。 UI, icon rendering, XML handling, and test windows. | 使用 Windows 上已有的框架与系统字体，不捆绑运行时或字体文件。 Uses the installed framework and system fonts. No runtime or font files are bundled. |
| [actions/checkout v7.0.1](https://github.com/actions/checkout/tree/3d3c42e5aac5ba805825da76410c181273ba90b1) · GitHub, Inc. and contributors | [Windows CI](.github/workflows/windows.yml) 固定引用上游提交，以只读权限检出源码。 The CI workflow invokes a pinned upstream action with read-only repository access. | [MIT · Copyright (c) 2018 GitHub, Inc. and contributors](https://github.com/actions/checkout/blob/3d3c42e5aac5ba805825da76410c181273ba90b1/LICENSE). 仅 CI 使用，未复制或打包该 Action。 Used in CI only. Its source and binaries are not bundled. |
| [GitHub MIT 模板 / MIT template](https://api.github.com/licenses/mit) · [原文 / source](https://github.com/github/choosealicense.com/blob/gh-pages/_licenses/mit.txt) | [LICENSE](LICENSE) 使用标准许可文本并填写项目年份与署名。 The license uses the standard text with the project year and attribution. | [MIT](https://opensource.org/license/mit) 许可原文随发行包提供。 The distribution includes the full license. |

## Linux 运行与测试 / Linux runtime and tests

Linux 预览包不捆绑下列依赖。用户通过系统包管理器安装，许可文件由各软件包提供。
Install these dependencies with your distribution's package manager. Their licenses ship with those packages. The preview archive contains no dependency binaries or third-party library source.

- [Python and tkinter](https://docs.python.org/3/library/tkinter.html) · Python Software Foundation, [PSF license](https://docs.python.org/3/license.html). [Tcl/Tk](https://www.tcl-lang.org/software/tcltk/license.html) supplies the GUI.
- [Python Xlib](https://github.com/python-xlib/python-xlib) · Peter Liljenberg and contributors, [LGPL-2.1-or-later](https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html). 窗口定位、事件发送与快捷键 / Window selection, event delivery and shortcuts.
- [XSendEvent](https://manpages.debian.org/bookworm/libx11-doc/XSendEvent.3.en.html), [XGrabKey](https://manpages.debian.org/bookworm/libx11-doc/XGrabKey.3.en.html) · X.Org API references. [Xvfb](https://www.x.org/archive/X11R7.7/doc/man/man1/Xvfb.1.xhtml) 与 XTEST 仅用于隔离测试 / isolated tests only.

## 图标、示例与产品名 / Artwork, examples, and product names

- [Pointer.ico](src/Pointer.ico) 由项目的 [IconDesign.cs](src/IconDesign.cs) 绘制。说明图片来自项目测试窗口和虚构点位。 The icon has an in-repository drawing source. Documentation images show synthetic test data in the project's own UI.
- 微信、Weixin、WeChat、Qt 和 Chromium 等名称仅用于说明兼容范围或识别窗口类。程序未包含这些产品的 SDK、商标图像或源代码，亦无官方合作或背书。 These product names identify compatibility cases and window classes. No SDKs, brand artwork, or source code from these products are included. No endorsement is implied.
- 参考资料的版权归各自权利人所有。Linux 资料用于后续设计。 The linked documentation belongs to its respective rights holders. Linux sources describe design options.

## 界面设计参考 / Interface design references

- Apple [Typography](https://developer.apple.com/design/human-interface-guidelines/typography) 与 [Layout](https://developer.apple.com/design/human-interface-guidelines/layout) 用于核对层次、留白和可读性。We reviewed the hierarchy, spacing and legibility against Apple's Human Interface Guidelines.
- Microsoft [键盘快捷键 / Keyboard accelerators](https://learn.microsoft.com/windows/apps/develop/input/keyboard-accelerators) 与 [系统字体 / International fonts](https://learn.microsoft.com/windows/apps/design/globalizing/loc-international-fonts) 用于选择键位提示方式及 Windows 本机字体。We consulted these guides on shortcut labels and installed system fonts.
- Vercel [Web Interface Guidelines](https://github.com/vercel-labs/web-interface-guidelines) 供检查键盘焦点、按键替代操作和错误提示。We consulted Vercel's checklist for focus, alternative inputs and validation feedback.

这些参考资料的权利归各自作者所有。发行包未复制其代码、美术或字体文件。The authors retain rights to their materials. No code, artwork or fonts from these guides are distributed.

## Android 0.1.0

安卓应用使用系统框架。图标由本项目的 [vector XML](android/app/src/main/res/drawable/ic_runner.xml) 定义，图片来自自建测试页和虚拟机。检查本次代码与构建记录，未发现直接复制的第三方实现。以下工具、库、模拟器和镜像用于开发、构建或测试，均不随 APK 分发。

The Android app uses framework APIs. The [vector icon](android/app/src/main/res/drawable/ic_runner.xml) is part of this project. Screenshots show our app and synthetic fixture in a VM. The reviewed code and build record show no copied third-party implementation. These development, build and test components are external to the APK.

| 环节 / Use | 组件与来源 / Components and upstream sources |
| --- | --- |
| 编译、签名 / Compilation and signing | [Eclipse Temurin](https://adoptium.net/) · [AAPT2](https://developer.android.com/tools/aapt2) · [D8 / R8](https://r8.googlesource.com/r8/) · [apksig](https://android.googlesource.com/platform/tools/apksig/) · [android-all](https://repo.maven.apache.org/maven2/org/robolectric/android-all/15-robolectric-12650502/) · [固定版本和哈希 / Pinned versions and hashes](android/Prepare-Tools.ps1) |
| 界面测试 / UI tests | [Apache Maven](https://maven.apache.org/) · [Robolectric](https://github.com/robolectric/robolectric) · [JUnit 4](https://github.com/junit-team/junit4) · [依赖声明 / Test dependencies](android/test/robo/pom.xml) |
| 本地虚拟机 / Local VM | [QEMU](https://www.qemu.org/) · [Windows builds](https://qemu.weilnetz.de/w64/) · [Android-x86](https://www.android-x86.org/releases/releasenote-9-0-r2.html) · [adb-shell](https://github.com/JeffLIrion/adb_shell) · [7-Zip](https://www.7-zip.org/) |

## 完整项目包 / Complete bundle

[演示启动脚本](android/demo/Start-Demo.ps1)通过命令行调用用户自备的 [QEMU](https://www.qemu.org/docs/master/system/invocation.html)、[Android-x86 9.0-r2](https://www.android-x86.org/releases/releasenote-9-0-r2.html) 和 Windows tar。完整包不含这些工具或镜像。[A/B 测试页](android/test/target/java/io/github/lyh11123/testtarget/TargetActivity.java)由本项目提供，使用独立的测试签名。

The [demo launcher](android/demo/Start-Demo.ps1) calls the user's QEMU, Android-x86 9.0-r2 image and Windows tar. These external components are excluded from the bundle. The [A/B test app](android/test/target/java/io/github/lyh11123/testtarget/TargetActivity.java) comes from this project and uses a separate test signature.

## 后续贡献 / Future contributions

引入外部代码或素材时，请在提交中记录上游作者、项目、固定版本或提交、文件链接、许可证、对应本地路径以及修改范围。按原许可随附所需声明与许可全文，来源或授权不清时请勿提交。

For external code or assets, include the author, project, pinned revision, file URL, license, destination path, and changes. Preserve any required notices and license texts. Do not contribute material with unresolved provenance or reuse rights.
