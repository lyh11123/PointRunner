# PointRunner · 技术参考 / Technical references

本页按用途列出所查阅的接口文档。第三方组件和许可说明见 [第三方声明](../THIRD_PARTY_NOTICES.md)。

This page groups API references by how they were used. See [third-party notices](../THIRD_PARTY_NOTICES.md) for component and license information.

## 开发时查阅的文档 / Sources consulted during development

这些 Microsoft Learn 文档对应 [WindowTarget.cs](../src/WindowTarget.cs) 的窗口选择、归属检查和后台消息投递逻辑。

These Microsoft Learn pages informed window selection, ownership checks and background message delivery in [WindowTarget.cs](../src/WindowTarget.cs).

| Microsoft Learn | 与实现的关系 | How PointRunner uses it |
| --- | --- | --- |
| [WindowFromPoint](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-windowfrompoint) | 绑定时从鼠标的屏幕坐标找到窗口，再定位顶层窗口。 | Binding starts with the window under the pointer and resolves its top-level ancestor. |
| [FindWindowExW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-findwindowexw) · [GetWindowRect](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getwindowrect) | 略过已知绘制层时，按窗口叠放顺序核对同级控件的屏幕范围。遇到其他覆盖点击位置的透明控件时暂停。 | When skipping a known paint layer, check sibling bounds in stacking order. Pause if another transparent control covers the point. |
| [ChildWindowFromPointEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-childwindowfrompointex) | 每次查找只覆盖直属子窗口，因此逐层定位接收消息的控件。 | Each call searches immediate children. PointRunner walks down the hierarchy to find the recipient. |
| [PROCESSENTRY32W](https://learn.microsoft.com/en-us/windows/win32/api/tlhelp32/ns-tlhelp32-processentry32w) | 绑定特定嵌入式渲染窗口时，结合进程路径和父进程 ID 核对归属。 | For a supported embedded renderer, binding checks the parent process ID alongside the executable path. |
| [WM_LBUTTONDOWN](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-lbuttondown) | 左键按下消息携带按键状态，坐标相对于接收窗口的客户区。 | The left-button message carries key state and coordinates relative to the recipient’s client area. |
| [PostMessageW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-postmessagew) | 后台模式异步投递消息。「已发送」表示消息已入队，目标应用仍可能忽略它。 | Background messages are queued asynchronously. The sent count cannot confirm that the app acted on them. |
| [Raw Input overview](https://learn.microsoft.com/en-us/windows/win32/inputdev/about-raw-input) | 依赖 `WM_INPUT` 读取设备数据的应用可能不响应普通鼠标消息。 | Apps that rely on device data through `WM_INPUT` may ignore ordinary mouse messages. |

## 发布前核对 / Release cross-checks

准备 v1.0.0 时，另查阅了以下 Microsoft Learn 文档，核对 Windows 版的行为和限制。

The following Microsoft Learn pages were checked separately when preparing the Windows v1.0.0 release.

| Microsoft Learn | 核对内容 | What was checked |
| --- | --- | --- |
| [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey) · [WM_HOTKEY](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-hotkey) | [Main.cs](../src/Main.cs) 注册全局热键。[Hotkeys.cs](../src/Hotkeys.cs) 在 v1.2.0 管理按键冲突和保存。[BindingUI.cs](../src/BindingUI.cs) 在运行键或全停键不可用时阻止启动。 | [Hotkeys.cs](../src/Hotkeys.cs) handles conflicts and local settings in v1.2.0. Playback requires both the configured Start/Pause and Stop all keys (defaults F8 and F9). |
| [MapWindowPoints](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-mapwindowpoints) · [PhysicalToLogicalPointForPerMonitorDPI](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-physicaltologicalpointforpermonitordpi) | 屏幕、父窗口和子窗口之间的坐标换算，以及接收窗口的 DPI 缩放。 | Mapping points between screen, parent and child coordinates, then accounting for the recipient’s DPI settings. |
| [GetAsyncKeyState](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-getasynckeystate) | [Engine.cs](../src/Engine.cs) 在前台点击前检查修饰键是否仍按下。 | Check for held modifiers before each foreground click. |
| [SendInput](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput) | [Engine.cs](../src/Engine.cs) 在前台模式检查实际插入的输入事件数。Windows 完整性级别可能限制输入。 | Foreground mode checks how many input events Windows accepted. Integrity levels may restrict input. |
| [WPF threading model](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/advanced/threading-model) | 执行线程通过 `Dispatcher.BeginInvoke` 将进度更新交给界面线程。 | The worker schedules progress updates on the UI thread through `Dispatcher.BeginInvoke`. |

v1.2.0 的[快捷键窗口](../src/ShortcutUI.cs)可录入按键组合，[局部循环窗口](../src/LoopDialog.cs)提供起止步骤选择。用[快捷键测试](../test/HotkeyTests.cs)模拟注册冲突和保存失败，无需抢占实际键位。

The [shortcut dialog](../src/ShortcutUI.cs) captures key combinations and the [loop dialog](../src/LoopDialog.cs) selects group endpoints. [Shortcut tests](../test/HotkeyTests.cs) simulate conflicts and persistence failures without claiming real shortcuts.

### Windows SDK 结构和消息 / Windows SDK structures and messages

发布前还对照了以下 P/Invoke 结构和消息定义。`PROCESSENTRY32W` 和 `WM_LBUTTONDOWN` 列在开发阶段的参考资料中。

These P/Invoke layouts and message definitions were also checked for release. The development sources above cover `PROCESSENTRY32W` and `WM_LBUTTONDOWN`.

| Microsoft Learn | 核对位置 | Where to look |
| --- | --- | --- |
| [INPUT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-input) · [MOUSEINPUT](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-mouseinput) | [Engine.cs](../src/Engine.cs) 的鼠标事件字段和指针对齐。 | Mouse-event fields and pointer alignment in `NativeMouse`. |
| [POINT](https://learn.microsoft.com/en-us/windows/win32/api/windef/ns-windef-point) · [RECT](https://learn.microsoft.com/en-us/windows/win32/api/windef/ns-windef-rect) | 光标位置、客户区边界和两点间的相对偏移。 | Cursor position, client bounds and the offset between two mapped points. |
| [WM_LBUTTONUP](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-lbuttonup) · [WM_LBUTTONDBLCLK](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-lbuttondblclk) | [WindowTarget.cs](../src/WindowTarget.cs) 中双击的第二次按下和两次释放。 | The second press and both releases in a background double-click. |
| [WM_RBUTTONDOWN](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-rbuttondown) · [WM_RBUTTONUP](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-rbuttonup) | 右键按下和释放使用同一接收窗口。 | A right click sends both messages to the same recipient. |
| [WM_APP](https://learn.microsoft.com/en-us/windows/win32/winmsg/wm-app) | [Main.cs](../src/Main.cs) 通知已运行实例显示编辑器。 | A private message asks the running instance to show its editor. |
| [WNDCLASSW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/ns-winuser-wndclassw) · [WNDPROC](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nc-winuser-wndproc) · [RegisterClassW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerclassw) | [WeixinLayersTests.cs](../test/WeixinLayersTests.cs) 注册测试用窗口类并记录消息。 | The test registers a window class and uses its callback to record messages. |

## Android 与 Linux / Android and Linux

[安卓预览版](../android/README.md)使用无障碍服务。测试结论、构建工具和第三方说明分别见[验证记录](../android/TESTING.md)、[构建指南](../android/BUILD.md)、[依赖与版权](../THIRD_PARTY_NOTICES.md)。Linux 仍处于调研阶段。

The [Android preview](../android/README.md#english) uses an accessibility service. See [validation](../android/TESTING.md), [build tools](../android/BUILD.md) and [third-party notices](../THIRD_PARTY_NOTICES.md). Linux is in the research phase.

| 官方资料 / Official sources | 调研问题 | Research question |
| --- | --- | --- |
| Android Developers · [Create an accessibility service](https://developer.android.com/guide/topics/ui/accessibility/service) · [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService) | 如何限制服务权限、声明手势能力并处理 `dispatchGesture` 取消回调？ | How can the service limit permissions, declare gesture support and handle cancellation of a dispatched gesture? |
| Google Play · [Use of the AccessibilityService API](https://support.google.com/googleplay/android-developer/answer/10964491?hl=en) | 用户编排的固定操作受哪些限制？上架前需完成哪些披露、同意和申报流程？ | What limits apply to user-defined sequences, and what disclosures, consent and declarations would distribution require? |
| X.Org · [XTEST Extension Library](https://www.x.org/releases/current/doc/libXtst/xtestlib.html) | X11 会话能否模拟指针移动和按键，并在停止时正确释放按键？ | Can an X11 session simulate pointer movement and button events and release any held button on stop? |
| XDG Desktop Portal · [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) · [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html) | Wayland 桌面能否分别授权指针控制和全局停止热键？ | Can a Wayland desktop grant pointer control and bind a global stop shortcut through separate portal sessions? |

## 项目文档与测试组织 / Documentation and test organization

下列项目仅用于了解开源项目的文档和测试管理方法。没有将其源码、图像或文档段落纳入 PointRunner。

These projects informed documentation and testing practices. No code, images or passages were copied into PointRunner from them.

- [Genymobile / scrcpy](https://github.com/Genymobile/scrcpy#readme) · 分平台入口和使用说明 / Platform-specific entry points and usage
- [Microsoft / PowerToys](https://github.com/microsoft/PowerToys/releases) · 分版本下载和完整性校验 / Per-release downloads and verification
- [AutoHotkey](https://github.com/AutoHotkey/AutoHotkey#readme) · 区分用户使用、构建和支持渠道 / Separate usage, building and support
- [Android / Now in Android](https://github.com/android/nowinandroid#testing) · 区分本地与设备测试 / Local versus device tests
- [Android testing strategies](https://developer.android.com/training/testing/fundamentals/strategies) · [Robolectric](https://developer.android.com/training/testing/local-tests/robolectric) · [UI Automator](https://developer.android.com/training/testing/other-components/ui-automator) · 测试分层与跨应用测试方法。本版设备脚本使用 adb-shell。 / Test selection and external UI control. The device script uses adb-shell.
