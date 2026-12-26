# 贡献与反馈 · Contributing

## 报告问题 / Reporting an issue

在 [Issues](https://github.com/lyh11123/PointRunner/issues) 中写明系统版本、显示缩放、应用版本、后台或前台模式、复现步骤、预期与实际结果。用虚构点位重现。区分“浮窗计数没有增加”和“计数增加但目标没有反应”。请删去真实聊天、窗口标题、用户路径与方案文件。

In [Issues](https://github.com/lyh11123/PointRunner/issues), include your OS version, display scale, app version, playback mode, a minimal reproduction, expected behavior, and actual behavior. Use synthetic positions. Distinguish a frozen send counter from an application that ignores sent actions. Omit real chats, window titles, user paths, and plan files.

Windows 快捷键问题请提供操作名称、按键组合、界面提示和任务状态。请勿附上 `hotkeys.ini` 或个人方案。

For Windows shortcut issues, include the action, key combination, on-screen message and task state. Keep `hotkeys.ini` and personal plans private.

Android 问题请注明系统版本、屏幕方向、无障碍服务状态和点按间隔。可用[独立测试页](android/demo/README.md)中的 A/B 按钮复现，分别记录悬浮条计数与实际收到的顺序。请勿公开签名密钥、设备标识或敏感漏洞细节。

For Android, include the OS version, orientation, accessibility service state and timing. Reproduce with the [A/B fixture](android/demo/README.md) and report both the toolbar count and the recorded sequence. Keep signing keys, device identifiers and sensitive vulnerability details private.

## 修改与验证 / Changes and verification

1. 每次提交聚焦一个问题，说明用户能观察到的变化。Keep each change focused and describe its observable effect.
2. Windows 改动请运行[构建与测试](docs/BUILD.md)中的默认测试。窗口相关改动请在独立的测试窗口上运行可选桌面测试。For Windows changes, run the [default tests](docs/BUILD.md). For window behavior, also run the opt-in desktop suites against the dedicated fixtures.
3. 后台模式不得在目标失效时退回真实鼠标点击。确保全停键（默认 F9）始终可用，测试改键、冲突回退、暂停、恢复与旧版方案兼容性。Background mode must never fall back to system pointer input. Keep the configured emergency stop key (default F9) available. Test rebinding, conflicts, pause, resume and legacy plans.
4. 安卓改动请按[构建指南](android/BUILD.md)测试，说明是逻辑测试、框架测试还是[系统手势实测](android/TESTING.md)。使用独立的测试密钥。For Android, follow the [build guide](android/BUILD.md) with a test key. Distinguish logic tests, framework tests and [system-level gesture checks](android/TESTING.md).
5. 保持读者文档中英文一致。第三方代码、代码片段、图标和字体的来源、许可及修改记录请按[第三方说明](THIRD_PARTY_NOTICES.md)登记。Keep both languages in sync. Record third-party code, snippets, artwork, fonts, licenses, and changes in [the notices](THIRD_PARTY_NOTICES.md).
6. 发布前用[发布指南](docs/RELEASE.md)核对两端下载、版本与校验文件。Before publishing, follow the [release guide](docs/RELEASE.md) to check downloads, versions and checksums for both platforms.

提交贡献前请确保有权按本项目的 [MIT 许可](LICENSE) 授权。Please ensure you may contribute the material under the project's [MIT license](LICENSE).
