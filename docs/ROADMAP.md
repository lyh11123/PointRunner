# PointRunner · 路线图 / Roadmap

**Windows v1.1.0 正式版**和 **[Android 0.1.0 预览版](../android/README.md)** 分别发布。Linux 仍在调研。以下计划暂无发布日期。

**Windows v1.1.0 stable** and **[Android 0.1.0 preview](../android/README.md#english)** ship separately. Linux remains under investigation. Upcoming features have no scheduled dates.

## 1 · Windows 运行控制 / Windows playback controls

**v1.1.0 已支持多任务。** 后台方案可共用一个窗口，分别计时。同一窗口每次接收一个完整的左键、右键或双击动作。等待期间其他方案可以点击。前台方案独占运行。详见[复核步骤](BUILD.md)。

**v1.1.0 supports parallel tasks.** Background plans can share a window and use independent timers. Each window receives one complete left click, right click or double-click at a time. Another plan may click during a wait. Foreground plans run alone. See the [verification steps](BUILD.md#english).

下一步计划支持自定义热键并扩大多显示器测试范围。

The next steps are configurable shortcuts and broader multi-monitor testing.

**验收目标 / Acceptance criteria**

- 切回编辑器时，后台任务应照常启动或继续，前台任务应暂停。用「任务」切换方案，验证 F8 和「停止当前」只控制所选任务，单个任务报错不打断其他任务。<br>
  Reopening the editor should allow background tasks to start or continue and pause foreground playback. Switch plans in 任务 (Tasks). Check that F8 and 停止当前 (Stop current) affect only the selection and that one task's error leaves other tasks running.
- 取点时用 F6 记录，F7 返回，其他方案继续运行。F7 被占用时改用 Shift+F7，两者均被占用时从任务栏返回。选窗或取点时，F9 仍应停止全部任务。<br>
  Use F6 to record points and F7 to return while other plans keep running. If F7 is busy, use Shift+F7. If both are busy, restore the editor from the taskbar. F9 must stop every task even during window selection or recording.
- 更换热键发生冲突时保留原设置。在准备启动、长时间等待或无限循环时按下停止热键，程序应停止安排后续点击。已入队的消息仍可能生效。<br>
  Keep the original bindings if a replacement conflicts. Stopping during startup, a long wait or an indefinite loop must prevent the next click from being scheduled. Messages already queued may still take effect.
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

分别评估两种桌面会话下的前台操作。Windows 后台窗口消息模式不在本阶段范围内。

Evaluate foreground input separately for each session type. Windows-style background window messages are outside this stage.

| 会话 / Session | 验收目标 | Acceptance criteria |
| --- | --- | --- |
| X11 · [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html) | 检测扩展和全局停止热键。验证指针移动、按下与释放。任一必需能力不可用时阻止启动。 | Check the extension and global stop shortcut. Verify pointer movement and paired button events. Block startup when a required capability is missing. |
| Wayland · [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) · [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) | 通过桌面门户申请指针控制并绑定停止热键。用户拒绝、会话关闭或坐标映射不明确时，不再发送输入。 | Request pointer control and bind a stop shortcut through the desktop portals. Send no further input if permission is denied, a session closes or coordinate mapping is uncertain. |

各桌面环境的支持情况需单独验证。计划逐项公布测试环境、权限要求和已知限制。相关接口见[技术参考](REFERENCES.md)。

Support must be tested per desktop environment. The plan is to publish tested configurations, permission requirements and known limitations for each. See the [technical references](REFERENCES.md) for the relevant APIs.
