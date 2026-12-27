# PointRunner · 路线图 / Roadmap

**Windows v1.2.0 正式版**和 **[Android 0.1.0 预览版](../android/README.md)** 在[同一发布页](https://github.com/lyh11123/PointRunner/releases/tag/v1.2.0)下载，分别维护版本号。Linux 仍在调研，暂无可用包。以下待办暂无发布日期。

**Windows v1.2.0 stable** and the **[Android 0.1.0 preview](../android/README.md#english)** have separate versions on the [same release page](https://github.com/lyh11123/PointRunner/releases/tag/v1.2.0). Linux is under investigation and has no published build. Upcoming features have no scheduled dates.

## 1 · Windows 运行控制 / Windows playback controls

**已完成** · v1.1.0 支持多个后台方案独立计时，按完整的单次动作排队，同一窗口也能共用。前台方案仍独占运行。v1.2.0 增加四个可自定义的全局快捷键和起止步骤选择器。下一步扩大多显示器测试范围。详见[复核步骤](BUILD.md)。

**Shipped** · Since v1.1.0 background plans can share a window, run independent timers and queue one complete action at a time. Foreground plans run alone. Version 1.2.0 adds four configurable global shortcuts and a picker for group endpoints. Broader multi-monitor tests are next. See the [verification steps](BUILD.md#english).

**验收目标 / Acceptance criteria**

- 编辑器恢复时，后台任务应照常运行，前台任务应暂停。运行键（默认 F8）和「停止当前」只控制选中任务。单个任务报错不打断其他任务。<br>
  Restoring the editor should leave background tasks running and pause foreground playback. Start/Pause (default F8) and Stop current affect only the selected task. One task failing should leave other tasks running.
- 默认用 F6 取点、F7 返回。F7 被占用时可通过任务栏恢复窗口，或在任务结束后改键。全停键（默认 F9）在选窗、取点、准备启动、等待和无限循环时均应生效。更换后旧键不再全停。已入队的消息仍可能生效。<br>
  The defaults are F6 to record and F7 to finish. If F7 is unavailable, restore the editor from the taskbar or rebind it after stopping tasks. Stop all (default F9) must work during target selection, recording, startup, waits and indefinite loops. After rebinding, the old key no longer stops tasks. Already queued messages may still take effect.
- 更换热键发生冲突时应保留原设置。使用「局部循环」选择起止步骤时，可以单独选择同一步，不允许分组交叠或嵌套。<br>
  Keep the original bindings if a replacement conflicts. Group endpoints can select the same step. Reject overlapping and nested groups.
- 用不同缩放比例的双屏测试同一控件。移动窗口后应命中原控件，无法确认目标时应暂停。后台方案始终不接管系统指针。<br>
  Test a control on two displays with different scale factors. Moving the window must preserve the target or pause playback if it cannot be verified. Background plans must leave the system pointer alone.

## 2 · 可移植的方案 / Portable plans

计划将步骤顺序、局部循环和计时逻辑从平台输入接口中分离。跨设备迁移时，保留操作顺序，在目标设备重新取点。

Separate step order, group repeats and timing from platform input APIs. Preserve the sequence across devices and ask users to record positions again on the destination device.

**验收目标 / Acceptance criteria**

- 使用模拟输入加载现有 v1 和 v2 方案，核对动作顺序、次数和暂停后的剩余等待时间。<br>
  Load existing v1 and v2 plans with simulated input and check action order, repeat counts and remaining wait time after a pause.
- 导入方案后默认停止。缺少点位或遇到不支持的动作时，标明具体步骤并阻止运行。<br>
  Imported plans stay idle. If a point is missing or an action is unsupported, identify the affected steps and block playback.

## 3 · Android 前台点按原型 / Android foreground tap prototype

[安卓预览版](../android/TESTING.md)已完成虚拟机验证。下一步将检查不同厂商真机上的服务存活、触摸中断、缩放和多窗口行为。用户在系统设置中启用 [AccessibilityService](https://developer.android.com/guide/topics/ui/accessibility/service)，服务声明 `BIND_ACCESSIBILITY_SERVICE` 绑定权限和 `canPerformGestures` 能力。通过 [dispatchGesture](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService) 逐次发送点按。新手势可能中断用户正在进行的触摸操作。

The [Android preview](../android/TESTING.md) passed virtual machine tests. Next, verify service lifecycle, interruption, display scaling and multi-window behavior across physical phones. After explicit user activation, the service uses `dispatchGesture` to send one tap at a time. Dispatching a gesture can interrupt a touch already in progress.

**验收目标 / Acceptance criteria**

- 提供持续可见的停止按钮。服务未启用时禁止启动，服务断开、手势取消或屏幕旋转后停止发送，等待用户确认。<br>
  Keep a stop control visible. Block playback while the service is disabled. If it disconnects, a gesture is cancelled or the screen rotates, stop sending taps until the user confirms.
- 若计划上架，先复核 [Google Play 无障碍服务政策 / Google Play AccessibilityService policy](https://support.google.com/googleplay/android-developer/answer/10964491?hl=en)，明确用途和数据访问范围，完成适用的显著披露、用户同意、申报与审核。<br>
  Before any Google Play release, review the current policy, explain the purpose and data access, and complete applicable disclosure, consent, declaration and review steps.

## 4 · Linux 桌面原型 / Linux desktop prototypes

[X11 预览版](../linux/README.md) 通过定向合成事件操作单个窗口，F9 全停。后续优先验证更多窗口管理器、不同缩放比例与控件重建。全局前台输入与原生 Wayland 仍处于调研阶段。

The [X11 preview](../linux/README.md#english) targets a single window with synthetic events and supports F9 stop. Next, test more window managers, display scales and recreated controls. Global foreground input and native Wayland support remain research items.

| 会话 / Session | 验收目标 | Acceptance criteria |
| --- | --- | --- |
| X11 · [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html) | 检测扩展和全局停止热键。验证指针移动、按下与释放。任一必需能力不可用时阻止启动。 | Check the extension and global stop shortcut. Verify pointer movement and paired button events. Block startup when a required capability is missing. |
| Wayland · [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) · [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) | 通过桌面门户申请指针控制并绑定停止热键。用户拒绝、会话关闭或坐标映射不明确时，不再发送输入。 | Request pointer control and bind a stop shortcut through the desktop portals. Send no further input if permission is denied, a session closes or coordinate mapping is uncertain. |

各桌面环境的支持情况需单独验证。计划逐项公布测试环境、权限要求和已知限制。相关接口见[技术参考](REFERENCES.md)。

Support must be tested per desktop environment. The plan is to publish tested configurations, permission requirements and known limitations for each. See the [technical references](REFERENCES.md) for the relevant APIs.
