# 更新记录 · Changelog

## 未发布 / Unreleased

- Linux X11 预览版支持单窗口取点、顺序与间隔、整套循环、无点击预览、暂停、继续和 F9 全停。详见 [Linux 使用说明](linux/README.md)。
- 修复 Windows 创建后台副本时可能截断表情字符、导致方案库保存失败的问题。打包时转换 Linux 文档链接。
- The [Linux X11 preview](linux/README.md#english) binds one window and supports picking, ordering, delays, rounds, dry runs, pause, resume and F9 stop.
- Windows background copy names now preserve valid Unicode when shortened. The Windows archive links to the Linux guide at the packaged revision.

## Windows v1.2.0 · 2026-12-27 · 正式版 / Stable release

[Windows ZIP](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-v1.2.0-windows.zip) · [Android 0.1.0 APK](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-android-v0.1.0.apk) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/SHA256SUMS.txt) · [校验方法 / Verification](docs/RELEASE.md)

**简体中文**

- 取点、结束取点、开始或暂停、全部停止四个全局快捷键均可自定义。默认仍为 F6～F9。改动全停键后，F9 不再全停。键位冲突时会提示，不再自动添加 Shift。
- 停止所有任务后打开「快捷键」，点键位并按新键，点「保存并应用」。若发生冲突，原来可用的键位仍然有效。设置单独保存在 `hotkeys.ini`，原有 `plans.xml` 可继续使用。
- 「局部循环」可直接选择起始步骤、结束步骤和执行遍数，仍支持 Shift 连选。预览可帮助核对执行顺序。
- 同一发布页提供 Windows 免安装包、原签名 Android 0.1.0 预览版和统一校验清单。Android 应用功能未变。

**English**

- Rebind Record, Finish recording, Start/Pause and Stop all. F6–F9 remain the defaults. Changing Stop all releases F9 from that action. The app flags conflicts and no longer adds Shift automatically.
- Stop all tasks and open 快捷键 (Shortcuts). Select a binding, press the new key and click 保存并应用 (Save and apply). If a replacement conflicts, the current active bindings keep working. Shortcuts live in `hotkeys.ini` alongside existing `plans.xml` files.
- Select a group's first step, last step and total passes directly. Shift-selection still works. Preview the sequence to check the order.
- One release page now offers the portable Windows build, the original signed Android 0.1.0 preview and a shared checksum manifest. The Android app is unchanged.

## Windows v1.1.0 · 2026-12-16 · 正式版 / Stable release

[下载 Windows ZIP / Download Windows ZIP](https://github.com/lyh11123/PointRunner/releases/download/v1.1.0/PointRunner-v1.1.0-windows.zip) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/v1.1.0/SHA256SUMS.txt) · [使用说明 / User guide](使用说明.txt)

**简体中文**

从 v1.0.0 升级时请先退出旧版并备份 `plans.xml`，将它复制到新目录后再启动。每个后台方案需要重新绑定窗口。

- 多套后台方案可同时运行，也可以绑定同一窗口。各自计时，切回编辑器不再暂停后台任务。前台方案仍独占运行，切回编辑器时暂停。
- 在「任务」或方案下拉列表中选择任务，用 F8 开始、暂停或继续，点「停止当前」单独停止。右上角浮窗按编号汇总进度。运行中和暂停中的方案只读，单个任务报错不影响其他任务。
- F7 结束取点或取消选窗。F7 被占用时自动改用 Shift+F7。两者均被占用时可从任务栏返回。F9 随时停止全部任务，包括取点期间。
- 程序向同一窗口依次发送完整的左键、右键或双击动作。等待期间其他任务仍可点击，请避免并行操作菜单。
- 当前步骤中有无效数值时，编辑器保留标红的输入并提示修正，避免切换步骤后误用旧坐标。
- 后台任务异常退出时，浮窗显示任务编号。选择方案列表中标有「异常中止」的方案即可查看原因。
- 启动时若方案文件或备份被独占或暂时无法读取，程序会提示只读，防止覆盖原文件。解除占用或恢复读取权限后请重新启动。

**English**

To upgrade from v1.0.0, exit the old version, back up `plans.xml` and copy it into the new folder before the first launch. Bind each background plan to its target again.

- Background plans can run together, even in one window. Each keeps its own timing and continues when you reopen the editor. Foreground plans still run alone and pause on restore.
- Select a plan from 任务 (Tasks) or the plan list. F8 starts, pauses or resumes it. 停止当前 (Stop current) stops just that plan. The upper-right overlay summarizes tasks by number. Running and paused plans are read-only. An error affects only the task that encountered it.
- F7 finishes recording or cancels window selection. If F7 is in use, PointRunner switches to Shift+F7. If both are in use, restore the editor from the taskbar. F9 stops all tasks, even while recording.
- PointRunner sends one complete left click, right click or double-click at a time per window. Avoid menus because another plan can click during a wait.
- The editor keeps invalid values highlighted and asks you to fix them before switching steps, preventing accidental use of stale coordinates.
- If a background task fails, the overlay shows its number. Select the plan marked 异常中止 (Failed) in the dropdown to see the reason.
- If the plan file or its backup is locked or temporarily unreadable at startup, PointRunner shows a read-only warning to prevent overwriting the file. Release the lock or restore read access and reopen PointRunner.

## 完整项目包 / Complete bundle · 2026-12-16

[下载 ZIP / Download ZIP](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/PointRunner-bundle-v1.0.0.zip) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/SHA256SUMS.txt) · [使用指南 / Guide](docs/BUNDLE.md)

- 合并 Windows v1.0.0、Android 0.1.0 预览版、独立 A/B 测试页和源码。两端应用版本与签名状态不变。新增离线模拟器启动脚本与双语反馈模板，扩展打包、界面和 APK 自动校验。
- Combines Windows v1.0.0, Android preview 0.1.0, a separate A/B fixture and source. App versions and signing status are unchanged. Adds an offline VM launcher, bilingual feedback templates and automated checks for ZIP contents, UI behavior and APK builds.

## Android 0.1.0 · 2026-12-16 · 预览版 / Pre-release

**简体中文**

下载 `PointRunner-android-v0.1.0.apk`，用 `SHA256SUMS.txt` 核对后安装。最低 Android 8.0，支持简体中文和英语。当时的 Windows 正式版为 [v1.0.0](https://github.com/lyh11123/PointRunner/releases/tag/v1.0.0)。

- 手动开启无障碍服务后，通过悬浮条取点，依次点按。支持每点等待、固定轮数、持续执行、暂停、继续和停止。
- 仅限前台使用。手势可能中断手动触摸。检测到切换应用后清空任务。不要用于支付、发送、删除或授权。没有联网权限，不读取屏幕文字。
- 已在本地 Android-x86 9 虚拟机安装并检查跨应用手势。另有 43 项 Java 检查与 3 项 Android 15 框架测试。未用实体手机验证。

**English**

Download `PointRunner-android-v0.1.0.apk` and check it against `SHA256SUMS.txt` before installation. Requires Android 8.0+. English and Simplified Chinese. The stable Windows release at the time was [v1.0.0](https://github.com/lyh11123/PointRunner/releases/tag/v1.0.0).

- Manually enable the accessibility service. Use the overlay to pick positions, set per-point waits and rounds, repeat continuously, pause, resume or stop.
- Foreground only. Gestures can interrupt touches. Detected app switches clear the plan. Avoid payments, sending messages, deletion and permissions. No Internet permission or screen text access.
- Tested cross-app taps in a local Android-x86 9 VM, plus 43 Java checks and three Android 15 framework tests. Physical phones remain untested.

[使用说明 / Guide](https://github.com/lyh11123/PointRunner/blob/android-v0.1.0/android/README.md) · [测试 / Tests](https://github.com/lyh11123/PointRunner/blob/android-v0.1.0/android/TESTING.md) · [来源 / Credits](https://github.com/lyh11123/PointRunner/blob/android-v0.1.0/THIRD_PARTY_NOTICES.md)

APK SHA-256 · `e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5`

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
