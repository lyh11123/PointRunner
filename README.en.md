# PointRunner · 多点连点器

[简体中文](README.md) · **English**　|　[Download for Windows](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/PointRunner-v1.0.0-windows.zip) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/v1.0.0/SHA256SUMS.txt) · [Release notes](CHANGELOG.md)

Give a sequence of clicks to one window and keep using your mouse elsewhere. PointRunner is a portable Windows utility. Set the timing for each step, repeat part of a sequence, and pause or stop at any time.

**v1.0.0** · Windows 10 / 11 (64-bit) · .NET Framework 4.8 or a later 4.x release · Simplified Chinese interface · [MIT](LICENSE)

![A standalone test window bound to a plan with independent click and delay settings](docs/img/bound.png)

## First run

1. Download the Windows ZIP above. Extract all files to a writable folder and open `PointRunner.exe`. No clicks run at startup.
2. Open a window with a harmless control you can test. Choose **绑定并取点** (Bind and record). Hover over the window's content area and press **F6** once to bind it.
3. Hover over each position and press **F6** again to record it. Recording never clicks the target. Press **F9** to return to the editor.
4. Select one step and choose **试点一次** (Test once). This sends a real action. Check the result in the target app before trying a single round.
5. Press **F8** to start. The editor minimizes. Press **F8** again to pause or resume and **F9** to stop. Reopen the editor from the taskbar.

| Global key | While recording | During playback |
| --- | --- | --- |
| F6 | Bind a window or record a position | No new steps |
| F8 | Return to the editor with F9 first | Pause or resume |
| F9 | End recording and keep the recorded steps | Stop scheduling actions, even during a long wait |

## Two timing examples

**Repeat one action three times.** Set the action count to 3, the interval to 100 ms, and the post-step delay to 500 ms. Only the 500 ms delay applies after the third action. A double-click counts as one action.

**Repeat just the middle steps.** For a plan with A, B, C and D, select B and Shift-select C. Choose **局部循环** (Group repeat) and enter 3. The sequence becomes `A → B C → B C → B C → D`. Multiple disjoint groups are supported. **预览顺序** (Preview) displays the sequence without sending clicks.

## Is it running behind another window?

![Running status with three actions sent](docs/img/status.png)

A click-through overlay at the top right shows the round, step, wait countdown, total actions sent, and most recent send time. Pausing freezes the wait. The summary stays visible for about four seconds after the run ends.

- **Moving or covering the target** keeps playback running. Positions are relative to the target's content area.
- **Minimizing, hiding, closing, resizing or renaming the target** pauses the run. Unverified controls also trigger a pause. Bind the window again after restarting PointRunner.
- **Compatibility varies.** Some games, webpages and custom controls ignore background input. The counter tracks complete actions sent. Check the target app for the result. See the [Windows messaging references](docs/REFERENCES.md).
- **Legacy plans** in orange foreground mode move the real pointer. Restore the target to its original position, choose **转为后台副本** (Convert to a background copy), then check the points.

> Switching chats, scrolling, or changing tabs can move controls without changing the window title or size. Avoid sensitive actions such as sending messages, payments and deletion. F9 cannot recall previously sent actions.

## Local data and upgrades

Plans live beside the executable in `plans.xml` with the previous version in `plans.xml.bak`. They can contain application names, labels, coordinates and timing. Keep them private. To upgrade, extract the new release to its own folder, close PointRunner, copy your plan files and bind the target again. The application has no built-in telemetry or upload feature.

## Documentation

- [Bilingual guide with UI translations](使用说明.txt) · [Build and run six test suites](docs/BUILD.md) · [Contributing and issue reports](CONTRIBUTING.md)
- [Technical sources](docs/REFERENCES.md) · [Third-party code and licensing](THIRD_PARTY_NOTICES.md)
- [Android and Linux roadmap](docs/ROADMAP.md) · Only the Windows version is available today.

Copyright (c) 2026 lyh11123 · [MIT license](LICENSE) · [Chinese summary](LICENSE.zh-CN.md)
