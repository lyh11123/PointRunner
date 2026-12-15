# 贡献与反馈 · Contributing

## 报告问题 / Reporting an issue

在 [Issues](https://github.com/lyh11123/PointRunner/issues) 中写明系统版本、显示缩放、应用版本、后台或前台模式、复现步骤、预期与实际结果。用虚构点位重现。区分“浮窗计数没有增加”和“计数增加但目标没有反应”。请删去真实聊天、窗口标题、用户路径与方案文件。

In [Issues](https://github.com/lyh11123/PointRunner/issues), include your Windows version, display scale, app version, playback mode, a minimal reproduction, expected behavior, and actual behavior. Use synthetic positions. Distinguish a frozen send counter from an application that ignores sent actions. Omit real chats, window titles, user paths, and plan files.

## 修改与验证 / Changes and verification

1. 每次提交聚焦一个问题，说明用户能观察到的变化。Keep each change focused and describe its observable effect.
2. 运行[构建与测试](docs/BUILD.md)中的默认测试。窗口相关改动请在独立的测试窗口上运行可选桌面测试。Run the [default tests](docs/BUILD.md). For window behavior, also run the opt-in desktop suites against the dedicated fixtures.
3. 后台模式不得在目标失效时退回真实鼠标点击。保留 F9 停止能力，并测试暂停、恢复与旧版方案兼容性。Background mode must never fall back to system pointer input. Preserve F9 cancellation and test pause, resume, and backwards compatibility.
4. 保持读者文档中英文一致。第三方代码、代码片段、图标和字体的来源、许可及修改记录请按[第三方说明](THIRD_PARTY_NOTICES.md)登记。Keep both languages in sync. Record third-party code, snippets, artwork, fonts, licenses, and changes in [the notices](THIRD_PARTY_NOTICES.md).

提交贡献前请确保有权按本项目的 [MIT 许可](LICENSE) 授权。Please ensure you may contribute the material under the project's [MIT license](LICENSE).
