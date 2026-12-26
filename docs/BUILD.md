# 构建与测试 / Build and test

## 中文

在 64 位 Windows 10 或 11 上使用 Windows PowerShell 5.1 和 .NET Framework 4.8 或更高的 4.x 版本。脚本调用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，使用系统自带的 WPF 和 Windows Forms。无需 Visual Studio 或 NuGet。

要构建 Windows 正式版，请在独立的可写目录中解压 [v1.2.0 源码](https://github.com/lyh11123/PointRunner/archive/refs/tags/v1.2.0.zip)，或从 Git 检出 `v1.2.0` 标签。启动编译出的程序前请退出其他 PointRunner 实例，避免全局热键冲突。

在该源码的根目录运行以下命令。第一条生成 `bin\PointRunner.exe`，第二条编译并运行默认测试。命令中的执行策略只对本次 PowerShell 进程生效。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

- `EngineTests` 模拟点击，检查执行顺序、等待、暂停恢复，以及全停时保留未完整发送的错误。`PlanTests` 在临时目录中检查方案的编辑、保存、迁移和恢复。`HotkeyTests` 模拟全局快捷键注册，检查按键校验、冲突回退、保存与重载。三组均无需打开窗口或占用系统快捷键。
- 可选的桌面测试会打开测试窗口。请保持桌面解锁，测试期间尽量不要移动鼠标或切换窗口。以下命令先运行默认测试，再运行 `WindowTests`、`WeixinLayersTests`、`Smoke` 和 `BoundSmoke`。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1 -Interactive
```

桌面测试覆盖单层绘制窗口、叠放的透明控件、热键冲突和错误显示。使用自建窗口和模拟点击，无需登录微信，也不会控制系统鼠标。`BoundSmoke` 使用 `WindowTests.exe` 作为目标窗口。测试程序、临时文件和界面截图都位于 `bin\test\`。测试不会读取日常使用的 `plans.xml` 或 `hotkeys.ini`。

**手动复核并行任务**

以下步骤使用默认键。若修改过键位，请按照编辑器显示的键位操作。

1. 启动 `bin\PointRunner.exe`，按[使用说明](../使用说明.txt)第三节创建 A、B，绑定同一测试窗口内两个独立的按钮。各用 F6 取点、F7 返回。
2. 选 A 按 F8，立即从任务栏打开编辑器，确认 A 正常启动。切换到 B 并按 F8。检查右上角浮窗和测试窗口，确认 A 等待时 B 仍能点击。
3. 从「任务」选中 A，用 F8 暂停，再点「停止当前」。B 应继续运行。新建方案进入取点，按 F7 后 B 应继续。再次进入取点并按 F9，确认取点结束且全部任务停止。

**手动复核改键与局部循环**

1. 在独立的测试目录中运行程序，确保所有任务已停止且已结束取点。打开「快捷键」，尝试将两个动作设为同一键，确认无法保存。将「结束取点」设为 F10，点「保存并应用」。退出并重开，确认 F10 仍可结束取点。
2. 在测试用的四步方案中点任意一步，打开「局部循环」。选择第 2 步至第 3 步，填 3 遍并保存。用「预览顺序」核对 `1 → 2 → 3 → 2 → 3 → 2 → 3 → 4`。先按 Shift 选好连续两行也应能得到相同结果。
3. 确认所有任务已停止，将「全部停止」改到空闲的键。只在安全的测试窗口启动两个长等待任务，确认新键能全部停止，F9 已解除绑定。打开「快捷键」，点「恢复默认」再点「保存并应用」，确认恢复 F6～F9。个别键被占用时，检查界面是否明确提示，释放该键后再保存。
4. 如果「结束取点」被其他应用占用，核对编辑器是否显示任务栏提示。用任务栏恢复窗口，确认结束取点且其他后台任务继续执行。全停键不可用时，取点、试点和启动都应被阻止。

## English

Use 64-bit Windows 10 or 11 with Windows PowerShell 5.1 and .NET Framework 4.8 or a later 4.x release. The scripts use `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, WPF and Windows Forms. No Visual Studio or NuGet setup is needed.

To build the stable Windows version, extract the [v1.2.0 source](https://github.com/lyh11123/PointRunner/archive/refs/tags/v1.2.0.zip) into a separate writable folder or check out the `v1.2.0` tag. Exit other PointRunner instances before starting the app to avoid global shortcut conflicts.

From the source root, run the first command to build `bin\PointRunner.exe` and the second to compile and run the default tests. The execution policy applies only to each PowerShell process.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

- `EngineTests` simulates clicks to check ordering, delays, pause and resume, and error reporting when stopped during a partial send. `PlanTests` checks editing, persistence, migration and recovery using a temporary directory. `HotkeyTests` simulates global shortcut registration to test key validation, conflict recovery, saving and reloading. All three suites can run without opening windows or claiming system shortcuts.
- For optional desktop tests, keep the desktop unlocked and avoid moving the mouse or switching windows. The following command runs the default suites, then `WindowTests`, `WeixinLayersTests`, `Smoke` and `BoundSmoke`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1 -Interactive
```

Desktop tests cover a single paint layer, overlapping transparent controls, hotkey conflicts and error reporting. They open their own windows and simulate input without controlling the system pointer or requiring a Weixin account. `BoundSmoke` uses `WindowTests.exe` as its target. Test executables, temporary files and UI screenshots stay in `bin\test\`. The tests leave your own `plans.xml` and `hotkeys.ini` untouched.

**Check parallel tasks manually**

The steps below use the defaults. If you changed a binding, follow the shortcut displayed in the editor.

1. Open `bin\PointRunner.exe`. Follow section 3 of the [user guide](../使用说明.txt) to create A and B with separate buttons in one test window. Use F6 to record each point and F7 to return.
2. Select A and press F8. Immediately reopen the editor from the taskbar and verify A starts. Switch to B and press F8. Check the upper-right overlay and the target window to confirm B clicks while A waits.
3. Select A in 任务 (Tasks), pause it with F8 and click 停止当前 (Stop current). B should keep running. Create a plan, enter recording mode and press F7. B should continue. Enter recording mode again and press F9. Recording should end and all tasks should stop.

**Check shortcut and group editing manually**

1. Use an isolated test folder. Stop all tasks and finish recording. Open 快捷键 (Shortcuts) and assign the same key to two actions. Saving should be unavailable. Change Finish recording to F10, save and apply, then relaunch and verify that F10 still ends recording.
2. Click any step in a four-step test plan. Open 局部循环 (Group repeat), choose steps 2 through 3 and set three total passes. Save and preview `1 → 2 → 3 → 2 → 3 → 2 → 3 → 4`. Preselecting the two rows with Shift should give the same result.
3. Stop all tasks and rebind Stop all to a free key. Start two tasks with long waits on safe test controls. Verify the new key stops both and F9 is unbound. Choose 恢复默认 (Restore defaults), then 保存并应用 (Save and apply). Check that the defaults return. If a key is busy, verify that the app identifies it, then release it and retry.
4. If another app owns Finish recording, check for a taskbar hint. Restore the editor from the taskbar and confirm recording ends while other background tasks continue. If Stop all is unavailable, recording, testing and playback should all be blocked.

## 本地打包与稳定版校验 / Local packaging and stable release verification

在仓库根目录运行以下命令，重新编译、运行默认测试，并在 `bin\` 生成本地 ZIP 和 `SHA256SUMS.txt`。脚本只打包清单内的文件，排除本地方案、快捷键设置和测试输出，不会对外发布。

Run this command at the repository root to rebuild the app, run the default tests and create a local ZIP and `SHA256SUMS.txt` under `bin\`. The script packages only the listed files, excludes user plans, shortcut files and test output, and publishes nothing.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Package.ps1
~~~

需要同时准备 Windows ZIP、原版 Android APK 和两项校验值时，按[发布指南](RELEASE.md)使用 `scripts/New-Release.ps1`。

For a Windows ZIP, the original Android APK and a shared checksum manifest, use `scripts/New-Release.ps1` as shown in the [release guide](RELEASE.md).

校验 Windows v1.2.0 正式版时，把 ZIP 和同一版本的 `SHA256SUMS.txt` 放在同一个文件夹，在该目录运行以下命令。输出 `True` 表示校验值相符。

To verify the Windows v1.2.0 release, put the ZIP and its matching checksum file in one folder. Run the following there. A result of `True` means the hashes match.

~~~powershell
$file = 'PointRunner-v1.2.0-windows.zip'
$hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $file -ErrorAction Stop).Hash
(Get-Content -LiteralPath .\SHA256SUMS.txt -ErrorAction Stop) -contains "$hash  $file"
~~~

发行包未签名。校验值可用于检查下载完整性。旧版编译器及 ZIP 时间戳会影响构建结果，独立构建的文件哈希可能不同。

The executable is unsigned. The checksum checks the downloaded archive. Compiler metadata and ZIP timestamps can change, so an independent build may have a different hash.
