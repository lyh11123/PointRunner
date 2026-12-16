# PointRunner · Multi-point auto clicker

[简体中文](README.md) · **English**　|　[User guide](使用说明.txt) · [Changelog](CHANGELOG.md) · [Roadmap](#roadmap) · [Technical references](#technical-references) · [Report a problem](CONTRIBUTING.md)

PointRunner automates clicks and taps in the order you choose. On Windows, new plans run in the background. **Playback continues when another window covers the target and pauses when you minimize it.**

On Windows, choose a left click, right click or double-click for each step and set the count, interval and delay. Repeat a group of steps or the entire plan.

**[Download v1.0.0 for Windows (portable ZIP)](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/PointRunner-v1.0.0-windows.zip)** · [SHA-256 checksum](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/SHA256SUMS.txt) · [All releases](https://github.com/lyh11123/PointRunner/releases)

Windows 10 / 11 (64-bit) · .NET Framework 4.8 or a later 4.x release · Simplified Chinese interface · [MIT](LICENSE)

> **Windows 1.1.0 is an unreleased local test build.** To run several background plans at once, [build from the pull request](#build-and-test-on-windows). Both the Windows ZIP above and the complete bundle below contain Windows v1.0.0.

**[Download Android preview 0.1.0 (signed APK)](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk)** · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/SHA256SUMS.txt) · [Android guide](android/README.md#english)

Android 8.0+ · English and Simplified Chinese · Requires manual accessibility activation. **Foreground gestures may interrupt manual touches.**

**[Download the complete project](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/PointRunner-bundle-v1.0.0.zip)** · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/SHA256SUMS.txt) · [Contents and verification](docs/BUNDLE.md) · [VM demo](android/demo/README.md)

The ZIP includes Windows, the Android preview, an A/B test app and both source trees. Extract it and run `Windows\PointRunner.exe`. The optional VM demo requires a separate emulator and system image.

![Windows v1.0.0 bound to a standalone test window with independent click and delay settings](docs/img/bound.png)

*Windows v1.0.0 editor. The test build adds a 任务 (Tasks) button at the top.*

## Try one round on Windows

1. For the **stable release**, [check the ZIP's SHA-256 hash](docs/BUILD.md) and extract all files to a writable folder. For the **test build**, use a separate folder and exit the stable app first to avoid shortcut conflicts. Open `PointRunner.exe`. The executable is unsigned. No clicks run at startup.
2. Open a window with a harmless control you can test. Choose **绑定并取点** (Bind and record). Hover over the window's content area and press **F6** once to bind it.
3. Hover over each position and press **F6** again to record it. Recording itself sends no clicks. Press **F7** (test build default) or **F9** (stable) to return to the editor.
4. Select one step and choose **试点一次** (Test once). This sends a real action. Check the result in the target app. Reopen the editor from the taskbar, set **整套循环** (Rounds) to 1 and uncheck **一直循环** (Repeat forever).
5. Press **F8** to start. The editor minimizes. Press **F9** if anything goes wrong.

| Action | Windows v1.0.0 stable | Windows 1.1.0 local test build |
| --- | --- | --- |
| Finish recording or cancel window selection | F9 | F7 leaves other tasks running |
| Start, pause or resume | F8 | F8 controls the selected plan only |
| Stop | F9 stops the single task | **停止当前** (Stop current) stops the selected plan. **全停** (F9) stops all tasks. F9 also works during recording |
| Reopen the editor from the taskbar | Pauses playback | Background tasks continue, even during startup. Foreground playback still pauses |

The **test build** shows the active shortcut at the bottom of the editor. If F7 is in use, PointRunner switches to **Shift+F7**. If both are in use, restore the editor from the taskbar to finish recording or cancel window selection. Other tasks keep running. **F9 still stops all tasks.**

## Try two plans in the test build

![Two simultaneous background tasks in the 1.1.0 test build](docs/img/parallel.png)

![Status overlay with independent counts and waits for both tasks](docs/img/parallel-status.png)

1. Create background plans A and B. Record one harmless test button for each. Both buttons can be in the same window. Clear **一直循环** and set each plan to send one left click per round for 60 rounds. Set the post-step delay to 3000 ms for A and 1000 ms for B.
2. Select A and press **F8**. Reopen the editor from the taskbar, select B and press **F8**. The upper-right overlay shows each task's progress by number. B can click while A waits.
3. Reopen the editor. The **任务** (Tasks) button shows the task count. Use it to select A, or find A in the plan dropdown, which lists each plan's status. Press **F8** to pause A and check that B keeps running. Click **停止当前** to end A, then press **F9** to stop all remaining tasks.

Running and paused plans are read-only until stopped. An error affects only the task that encountered it. Minimizing a shared target pauses both plans. Foreground plans move the physical pointer and must run alone.

**Plans sharing a window can take turns between actions.** PointRunner sends a complete left click, right click or double-click before sending another action to that window. Another plan can click during a wait. Avoid menus, dialogs and controls that change the layout.

## Two timing examples

**Repeat one action three times.** Set the action count to 3, the interval to 100 ms, and the post-step delay to 500 ms. Only the 500 ms delay applies after the third action. A double-click counts as one action.

**Repeat just the middle steps.** For a plan with A, B, C and D, select B and Shift-select C. Choose **局部循环** (Group repeat) and enter 3. The sequence becomes `A → B C → B C → B C → D`. Multiple disjoint groups are supported. **预览顺序** (Preview) displays the sequence without sending clicks.

## Is it running behind another window?

![Windows v1.0.0 running status with three actions sent](docs/img/status.png)

The v1.0.0 overlay shown above lets clicks pass through. It shows the round, step, wait countdown, total actions sent, and most recent send time. Pausing freezes the wait. The summary stays visible for about four seconds after the run ends.

- **Moving or covering the target** keeps playback running. Positions are relative to the target's content area.
- **Minimizing, hiding, closing, resizing or renaming the target** pauses the run. Unverified controls also trigger a pause. Bind the window again after restarting PointRunner.
- **The counter goes up but nothing happens.** The counter tracks complete actions sent. Some games, webpages and custom controls ignore background messages. Use **试点一次** (Test once) to check the result in the target app.
- **Legacy plans** in orange foreground mode move the real pointer. Restore the target to its original position, choose **转为后台副本** (Convert to a background copy), then check the points.

> Switching chats, scrolling, or changing tabs can move controls without changing the window title or size. Avoid sensitive actions such as sending messages, payments and deletion. F9 cannot recall previously sent actions.

## Windows plans and upgrades

Plans live beside the executable in `plans.xml` with the previous version in `plans.xml.bak`. They can contain application names, labels, coordinates and timing. Keep them private. To upgrade, extract the new release to its own folder, close PointRunner, copy your plan files and bind the target again. The application has no built-in telemetry or upload feature.

## Try the Android preview

Review the disclosure and enable PointRunner in Accessibility settings. Choose **Show toolbar**, open the target app, tap **Pick** and touch a position. Repeat for each point. **Edit** sets delays and rounds. Start with one round. Zero means continuous playback.

<img alt="Home screen" src="android/docs/home-zh.png" width="210"> <img alt="Two positions and delays" src="android/docs/delays.png" width="210"> <img alt="ABAB received by the test app" src="android/docs/two-rounds.png" width="210">

The [Android 9 VM test](android/TESTING.md) recorded A, B, A, B in a separate app. We also ran 43 Java checks and three Android 15 framework tests. Physical phones remain untested.

The app has no Internet permission and does not read chat text. Switching apps stops playback and clears positions when detected. Events can be delayed and controls can move within an app. Avoid sensitive actions such as payments, sending messages and deletion. See the [Android build guide](android/BUILD.md).

## Roadmap

The stable Windows release and Android preview are versioned separately. See the [full roadmap](docs/ROADMAP.md) for test scenarios.

| Platform | Next steps |
| --- | --- |
| Windows | Add configurable shortcuts. Test whether clicks still reach the same control after moving a window between displays with different scale factors. |
| Android | Verify gestures, overlays, cancellation and screen-off behavior on physical phones across different vendors, densities and OS versions. Evaluate multiple saved plans. |
| Linux | Evaluate foreground input on X11 with [XTEST](https://www.x.org/releases/current/doc/libXtst/xtestlib.html). On Wayland, test permission to control the pointer through [RemoteDesktop](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.RemoteDesktop.html) and bind a stop key through [GlobalShortcuts](https://flatpak.github.io/xdg-desktop-portal/docs/doc-org.freedesktop.portal.GlobalShortcuts.html). |

Planned support for transferring plans between devices would preserve the step order, group repeats and delays. You would record positions again on the new device.

## Technical references

- [RunnerService.java](android/app/src/main/java/io/github/lyh11123/pointrunner/RunnerService.java) uses [AccessibilityService](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService) to dispatch gestures and [GestureResultCallback](https://developer.android.com/reference/android/accessibilityservice/AccessibilityService.GestureResultCallback) to track completion or cancellation.
- [WindowTarget.cs](src/WindowTarget.cs) uses [ChildWindowFromPointEx](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-childwindowfrompointex) to find the receiving control one level at a time. [PostMessageW](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-postmessagew) queues each message and returns without waiting for the app to process it.
- [Main.cs](src/Main.cs) registers global shortcuts with [RegisterHotKey](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-registerhotkey). If F8 or F9 fails to register, the [editor](src/BindingUI.cs) blocks playback. Free the conflicting shortcut and restart PointRunner.

[Full API references and source files](docs/REFERENCES.md) · [Contributing](CONTRIBUTING.md) · [Open an issue](https://github.com/lyh11123/PointRunner/issues)

## Build and test on Windows

To try 1.1.0, check out the pull request in a separate folder. Run these commands from the repository root in Windows PowerShell 5.1 to build `bin\PointRunner.exe` and run the default tests.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

To test window targeting and shortcut conflicts, keep the desktop unlocked and append `-Interactive` to the second command. The additional tests use dedicated windows. See the [build, test and packaging guide](docs/BUILD.md).

## License and distribution

Include the copyright and permission notices from [LICENSE](LICENSE) when distributing copies or substantial portions of the software. The Windows release uses the installed .NET Framework and bundles no third-party DLLs or NuGet packages. The project draws its icon with [IconDesign.cs](src/IconDesign.cs). See [third-party notices](THIRD_PARTY_NOTICES.md) for details on API references, build tools and assets.

Copyright (c) 2026 lyh11123 · [MIT license](LICENSE) · [Chinese summary](LICENSE.zh-CN.md)
