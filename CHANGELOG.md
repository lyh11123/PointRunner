# 更新记录 · Changelog

## v1.0.0 · 2026-12-16

### 简体中文

PointRunner · 多点连点器首次公开发布。适用于 64 位 Windows 10 / 11，需 .NET Framework 4.8 或更高的 4.x 版本。界面为简体中文，附中英文说明。

- 绑定单个窗口，按 F6 记录相对坐标，单独设置左键、右键、双击、次数、间隔和等待。
- 支持局部循环、指定轮数、持续循环、顺序预览和单步试点。F8 开始、暂停或继续，F9 停止。
- 目标被完全遮挡时可继续运行。右上角浮窗显示进度、已发次数、最近发送时间与等待倒计时。目标失效时暂停并提示。
- 方案自动保存在本机。旧版屏幕坐标方案可转为后台副本。

请下载 `PointRunner-v1.0.0-windows.zip`，对照 `SHA256SUMS.txt` 校验后解压。双击 `PointRunner.exe`，先在无风险的控件上试点。发行文件未进行代码签名。部分目标可能不响应后台消息。Android 和 Linux 尚在规划中。

### English

First public release of PointRunner · 多点连点器 for 64-bit Windows 10 / 11 with .NET Framework 4.8 or a later 4.x release. The interface is in Simplified Chinese. Chinese and English instructions are included.

- Bind one window and record relative positions with F6. Set left, right or double clicks, counts, intervals and delays for each step.
- Repeat groups or entire plans, preview the order, and test one action. F8 starts, pauses or resumes. F9 stops.
- Continue while fully covered. A click-through overlay shows progress, action count, last send time and wait countdown. Unavailable targets trigger a pause.
- Save plans locally and convert legacy screen coordinates to a separate background copy.

Download `PointRunner-v1.0.0-windows.zip`, verify it against `SHA256SUMS.txt`, then extract the archive. Open `PointRunner.exe` and test a harmless control first. This executable is unsigned. Some applications ignore background messages. Android and Linux support is planned.
