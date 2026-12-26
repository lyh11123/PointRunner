# PointRunner · Multi-point auto clicker

[简体中文](README.md) · **English**　|　[User guide](使用说明.txt) · [Changelog](CHANGELOG.md) · [Roadmap](#roadmap) · [Technical references](#technical-references) · [Report a problem](CONTRIBUTING.md)

PointRunner automates clicks in the order and at the intervals you choose. On Windows, **run multiple background plans at once** in separate windows or in the same window. You can keep using your mouse and reopen the editor to check progress or start another plan.

## Downloads

| Platform | Direct download | Requirements |
| --- | --- | --- |
| Windows | **[v1.2.0 stable · portable ZIP](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-v1.2.0-windows.zip)** | 64-bit Windows 10 / 11 with .NET Framework 4.8 or a later 4.x release. Simplified Chinese interface. |
| Android | **[0.1.0 preview · signed APK](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-android-v0.1.0.apk)** | Android 8.0+. English and Simplified Chinese. Enable the accessibility service manually. Foreground taps can interrupt manual touches. |

[SHA-256 checksums](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/SHA256SUMS.txt) · [Verification](docs/RELEASE.md) · [All releases](https://github.com/lyh11123/PointRunner/releases) · [Android guide](android/README.md#english) · [VM demo](android/demo/README.md) · [MIT](LICENSE)

**Windows v1.2.0 lets you change all four global shortcuts.** By default, F7 finishes recording and F9 stops every task. If F7 is in use, the editor flags the conflict and leaves the choice of a replacement to you. You can also pick group endpoints with the mouse. [Transfer your plans](#windows-plans-and-upgrades)

![Windows v1.2.0 editor with plan selection, task controls and shortcut settings](docs/img/parallel.png)

## Try one round on Windows

These examples use the defaults. If you change a shortcut, follow the key shown by the editor.

1. [Check the ZIP's SHA-256 hash](docs/RELEASE.md) and extract all files to a new writable folder. Exit any other version to avoid shortcut conflicts. Open `PointRunner.exe`. The executable is unsigned. No clicks run at startup.
2. Open a window with a harmless control you can test. Choose **绑定并取点** (Bind and record). Hover over the window's content area and press **F6** once to bind it.
3. Hover over each position and press **F6** again to record it. Recording itself sends no clicks. Press **F7** to return to the editor and keep the recorded points.
4. Select one step and choose **试点一次** (Test once). This sends a real action. Check the result in the target app. Reopen the editor from the taskbar, set **整套循环** (Rounds) to 1 and uncheck **一直循环** (Repeat forever).
5. Press **F8** to start. The editor minimizes. Press **F9** if anything goes wrong.

| Default key or button | Action |
| --- | --- |
| **F6** | Bind the target during window selection or add a step while recording |
| **F7** | Finish recording or cancel window selection while other tasks continue |
| **F8** | Start, pause or resume the selected plan |
| **停止当前** (Stop current) | Stop the selected plan only |
| **F9** or **全部停止** (Stop all) | Stop all tasks, even during recording |

## Change shortcuts and resolve conflicts

1. Finish recording and stop all tasks, including paused ones. Open **快捷键** (Shortcuts), select a binding, press a new key combination (Esc cancels capture) and click **保存并应用** (Save and apply). The change applies to all plans, even when another app is in front. **After rebinding Stop all, the previous shortcut no longer stops the tasks.**
2. Use F1–F11 alone or with Ctrl, Alt or Shift. Letters and number-row digits require Ctrl or Alt. Alt+F4 is unavailable. Avoid shortcuts you rely on in other apps. Each action needs its own shortcut.
3. If a proposed shortcut is busy, your active bindings stay in place. Free the key and retry or choose a different key. For example, use F10 to finish recording. Restoring the editor from the taskbar also ends recording and leaves other background tasks running.
4. Click **恢复默认** (Restore defaults), then **保存并应用** to reset. Settings live in `hotkeys.ini` beside the app. If the file is corrupt or unreadable, PointRunner warns you and temporarily uses the defaults.

Playback and Test once require both Start/Pause and Stop all. Recording requires both Record and Stop all.

![Windows v1.2.0 settings for recording, finishing, starting or pausing, and stopping all tasks](docs/img/hotkeys.png)

## Run two plans at once

1. Create background plans A and B. Record one harmless test button for each. Both buttons can be in the same window. Clear **一直循环** and set each plan to send one left click per round for 60 rounds. Set the post-step delay to 3000 ms for A and 1000 ms for B.
2. Select A and press **F8**. Reopen the editor from the taskbar, select B and press **F8**. The upper-right overlay shows each task's progress by number. B can click while A waits.
3. Reopen the editor. The **任务** (Tasks) button shows the task count. Use it to select A, or find A in the plan dropdown, which lists each plan's status. Press **F8** to pause A and check that B keeps running. Click **停止当前** to end A, then press **F9** to stop all remaining tasks.

Running and paused plans are read-only until stopped. An error affects only the task that encountered it. Minimizing a shared target pauses both plans. Foreground plans move the physical pointer and must run alone. Foreground playback stops if Ctrl, Alt, Shift or the Windows key is held before a click. Release the keys and check the target before restarting.

**Plans sharing a window can take turns between actions.** PointRunner sends a complete left click, right click or double-click before sending another action to that window. Another plan can click during a wait. Avoid menus, dialogs and controls that change the layout.

## Two timing examples

**Repeat one action three times.** Set the action count to 3, the interval to 100 ms, and the post-step delay to 500 ms. Only the 500 ms delay applies after the third action. A double-click counts as one action.

**Repeat just the middle steps.** For a plan with A, B, C and D, click any step and choose **局部循环** (Group repeat). Select B on the left and C on the right. Enter 3 total passes, including the first, then click **保存循环** (Save loop). You can also Shift-select B through C before opening the dialog. The sequence becomes `A → B C → B C → B C → D`. Multiple disjoint groups are supported. **预览顺序** (Preview) displays the sequence without sending clicks.

![Choosing loop endpoints and total passes](docs/img/loop.png)

## Is it running behind another window?

![Upper-right overlay showing each task's number, action count, last send time and remaining wait](docs/img/parallel-status.png)

The upper-right overlay shows the current task's round, step, action count, last send time and remaining wait, plus up to four other tasks. Clicks pass through the overlay. Pausing freezes the countdown. To see every task, open the editor and choose **任务** (Tasks).

- **Moving or covering the target** keeps playback running. Positions are relative to the target's content area.
- **Minimizing, hiding, closing, resizing or renaming the target** pauses the run. Unverified controls also trigger a pause. Bind the window again after restarting PointRunner.
- **A task fails.** The overlay shows its number. Open the plan dropdown and choose the plan marked 异常中止 (Failed) to see the reason at the bottom of the editor.
- **The counter goes up but nothing happens.** The counter tracks complete actions sent. Some games, webpages and custom controls ignore background messages. Use **试点一次** (Test once) to check the result in the target app.
- **Legacy plans** in orange foreground mode move the real pointer. Restore the target to its original position, choose **转为后台副本** (Convert to a background copy), then check the points.

> Switching chats, scrolling, or changing tabs can move controls without changing the window title or size. Avoid sensitive actions such as sending messages, payments and deletion. Stopping cannot recall previously sent actions.

## Windows plans and upgrades

1. Exit the old version and back up `plans.xml` beside the executable. Also back up `plans.xml.bak` and `hotkeys.ini` if present.
2. Extract the new ZIP to a separate folder. Before the first launch, copy `plans.xml` next to the new `PointRunner.exe`. Copy `hotkeys.ini` as well if you want to keep custom shortcuts.
3. Open the new version and select each background plan you want to run. Choose **绑定窗口** (Bind window) and press **F6** over the original app with its content area at the recorded size. Check the positions and test a step before starting playback.

If the plan file or its backup is locked or temporarily unreadable at startup, PointRunner opens in read-only mode to protect the original file. Release the lock or restore read access and reopen PointRunner.

Plan files can contain application names, labels, coordinates and timing. Keep them private. The app has no built-in telemetry or upload feature.

## Try the Android preview

Review the disclosure and enable PointRunner in Accessibility settings. Choose **Show toolbar**, open the target app, tap **Pick** and touch a position. Repeat for each point. **Edit** sets delays and rounds. Start with one round. Zero means continuous playback.

<img alt="Home screen" src="android/docs/home-zh.png" width="210"> <img alt="Two positions and delays" src="android/docs/delays.png" width="210"> <img alt="ABAB received by the test app" src="android/docs/two-rounds.png" width="210">

The [Android 9 VM test](android/TESTING.md) recorded A, B, A, B in a separate app. We also ran 43 Java checks and three Android 15 framework tests. Physical phones remain untested.

The app has no Internet permission and does not read chat text. Switching apps stops playback and clears positions when detected. Events can be delayed and controls can move within an app. Avoid sensitive actions such as payments, sending messages and deletion. See the [Android build guide](android/BUILD.md).

## Roadmap

The Windows stable build and Android preview share a download page and have separate version numbers. Linux support is under investigation. No Linux package is available yet. See the [full roadmap](docs/ROADMAP.md) for test scenarios.

| Platform | Next steps |
| --- | --- |
| Windows | Test whether clicks still reach the same control after moving a window between displays with different scale factors. |
| Android | Verify gestures, overlays, cancellation and screen-off behavior on physical phones across different vendors, densities and OS versions. Evaluate multiple saved plans. |
| Linux | Evaluate foreground input on X11 with [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html). On Wayland, test permission to control the pointer through [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) and bind a stop key through [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html). |

The [archived project bundle v1.0.0](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/PointRunner-bundle-v1.0.0.zip) ([checksum](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/SHA256SUMS.txt) · [contents and verification](docs/BUNDLE.md)) includes Windows v1.0.0, the Android preview, an A/B test app and both source trees.

Planned support for transferring plans between devices would preserve the step order, group repeats and delays. You would record positions again on the new device.

## Technical references

- [RunnerService.java](android/app/src/main/java/io/github/lyh11123/pointrunner/RunnerService.java) uses [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService) to dispatch gestures and [GestureResultCallback](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService.GestureResultCallback) to track completion or cancellation.
- [WindowTarget.cs](src/WindowTarget.cs) uses [ChildWindowFromPointEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-childwindowfrompointex) to find the receiving control one level at a time. [PostMessageW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-postmessagew) queues each message and returns without waiting for the app to process it.
- [Main.cs](src/Main.cs) registers global shortcuts with [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey). [Hotkeys.cs](src/Hotkeys.cs) handles conflicts and local storage. The [editor](src/BindingUI.cs) blocks playback if Start/Pause or Stop all is unavailable.

[Full API references and source files](docs/REFERENCES.md) · [Contributing](CONTRIBUTING.md) · [Open an issue](https://github.com/lyh11123/PointRunner/issues)

## Build and test on Windows

Download and extract the [v1.2.0 source code](https://github.com/lyh11123/PointRunner/archive/refs/tags/v1.2.0.zip). Run these commands from the repository root in Windows PowerShell 5.1 to build `bin\PointRunner.exe` and run the default tests.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

To test window targeting and shortcut conflicts, keep the desktop unlocked and append `-Interactive` to the second command. The additional tests use dedicated windows. See the [build, test and packaging guide](docs/BUILD.md).

## License and distribution

Include the copyright and permission notices from [LICENSE](LICENSE) when distributing copies or substantial portions of the software. The Windows release uses the installed .NET Framework and bundles no third-party DLLs or NuGet packages. The project draws its icon with [IconDesign.cs](src/IconDesign.cs). See [third-party notices](THIRD_PARTY_NOTICES.md) for details on API references, build tools and assets.

Copyright (c) 2026 lyh11123 · [MIT license](LICENSE) · [Chinese summary](LICENSE.zh-CN.md)
