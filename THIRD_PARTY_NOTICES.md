# 第三方代码与版权说明 · Third-party notices

**PointRunner · 多点连点器 v1.0.0**

Copyright (c) 2026 lyh11123 · [MIT](LICENSE) · [中文说明](LICENSE.zh-CN.md)

## 审查范围 / Scope

本次检查了发布源码中的 C#、XAML、清单、图标生成代码、测试、构建脚本、工作流和发行包清单。项目在 OpenAI Codex 辅助下开发。根据开发记录和本次检查，未发现从第三方仓库或文章直接复制或改写后纳入发行包的实现代码，也没有随包分发的第三方 DLL 或 NuGet 包。此结论限于可核对的项目记录与文件。

The review covers the released C#, XAML, manifest, icon generator, tests, build scripts, workflow, and package inventory. The project was developed with assistance from OpenAI Codex. The available development record and file review identified no third-party implementation copied or adapted into the distribution from an external repository or article. The archive includes no third-party DLLs or NuGet packages.

## 来源与使用范围 / Sources and usage

| 来源 / Source | 项目中的用途 / Use | 许可和分发 / License and distribution |
|---|---|---|
| [Windows SDK / Win32](https://learn.microsoft.com/windows/win32/api/) · Microsoft | [WindowTarget.cs](src/WindowTarget.cs)、[Engine.cs](src/Engine.cs)、[Main.cs](src/Main.cs)、[RunFeedback.cs](src/RunFeedback.cs) 及测试中的本机函数签名、结构字段、消息编号和标志值与公开接口相对应。具体接口见[技术参考](docs/REFERENCES.md)。 The C# interop declarations, structure layouts, message IDs, and flags follow the published Windows interfaces. | 调用系统 API，不分发 SDK、头文件或系统库。 The SDK, header files, and system libraries are not redistributed. |
| [.NET Framework](https://learn.microsoft.com/dotnet/framework/) · [WPF](https://learn.microsoft.com/dotnet/desktop/wpf/) · [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/) · Microsoft | 运行界面、绘制图标、管理 XML 和测试窗口。 UI, icon rendering, XML handling, and test windows. | 使用 Windows 上已有的框架与系统字体，不捆绑运行时或字体文件。 Uses the installed framework and system fonts. No runtime or font files are bundled. |
| [actions/checkout v7.0.1](https://github.com/actions/checkout/tree/3d3c42e5aac5ba805825da76410c181273ba90b1) · GitHub, Inc. and contributors | [Windows CI](.github/workflows/windows.yml) 固定引用上游提交，以只读权限检出源码。 The CI workflow invokes a pinned upstream action with read-only repository access. | [MIT · Copyright (c) 2018 GitHub, Inc. and contributors](https://github.com/actions/checkout/blob/3d3c42e5aac5ba805825da76410c181273ba90b1/LICENSE). 仅 CI 使用，未复制或打包该 Action。 Used in CI only. Its source and binaries are not bundled. |
| [GitHub MIT 模板 / MIT template](https://api.github.com/licenses/mit) · [原文 / source](https://github.com/github/choosealicense.com/blob/gh-pages/_licenses/mit.txt) | [LICENSE](LICENSE) 使用标准许可文本并填写项目年份与署名。 The license uses the standard text with the project year and attribution. | [MIT](https://opensource.org/license/mit) 许可原文随发行包提供。 The distribution includes the full license. |

## 图标、示例与产品名 / Artwork, examples, and product names

- [Pointer.ico](src/Pointer.ico) 由项目的 [IconDesign.cs](src/IconDesign.cs) 绘制。说明图片来自项目测试窗口和虚构点位。 The icon has an in-repository drawing source. Documentation images show synthetic test data in the project's own UI.
- 微信、Weixin、WeChat、Qt 和 Chromium 等名称仅用于说明兼容范围或识别窗口类。程序未包含这些产品的 SDK、商标图像或源代码，亦无官方合作或背书。 These product names identify compatibility cases and window classes. No SDKs, brand artwork, or source code from these products are included. No endorsement is implied.
- 参考资料的版权归各自权利人所有。Android 和 Linux 的资料属于后续设计参考。 The linked documentation belongs to its respective rights holders. Android and Linux sources describe future design options.

## 后续贡献 / Future contributions

引入外部代码或素材时，请在提交中记录上游作者、项目、固定版本或提交、文件链接、许可证、对应本地路径以及修改范围。按原许可随附所需声明与许可全文，来源或授权不清时请勿提交。

For external code or assets, include the author, project, pinned revision, file URL, license, destination path, and changes. Preserve any required notices and license texts. Do not contribute material with unresolved provenance or reuse rights.
