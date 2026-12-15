# 构建与测试 / Build and test

## 中文

在 64 位 Windows 10 或 11 上使用 Windows PowerShell 5.1 和 .NET Framework 4.8 或更高的 4.x 版本。脚本调用 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，使用系统自带的 WPF 和 Windows Forms。无需 Visual Studio 或 NuGet。

在仓库根目录运行以下命令。第一条生成 `bin\PointRunner.exe`，第二条编译并运行默认测试。命令中的执行策略只对本次 PowerShell 进程生效。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

- `EngineTests` 模拟点击，检查执行顺序、等待、暂停恢复，以及按 F9 时保留未完整发送的错误。`PlanTests` 在临时目录中检查方案的编辑、保存、迁移和恢复。两组测试均可用于 Windows CI。
- 可选的桌面测试会打开测试窗口。请保持桌面解锁并避免切换窗口。以下命令先运行默认测试，再运行 `WindowTests`、`WeixinLayersTests`、`Smoke` 和 `BoundSmoke`。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1 -Interactive
```

桌面测试覆盖单层绘制窗口、叠放的透明控件、热键冲突和错误显示。使用自建窗口和模拟点击，无需登录微信，也不会控制系统鼠标。`BoundSmoke` 使用 `WindowTests.exe` 作为目标窗口。测试程序、临时文件和界面截图都位于 `bin\test\`。测试不会读取日常使用的 `plans.xml`。

## English

Use 64-bit Windows 10 or 11 with Windows PowerShell 5.1 and .NET Framework 4.8 or a later 4.x release. The scripts use `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`, WPF and Windows Forms. No Visual Studio or NuGet setup is needed.

From the repository root, run the first command to build `bin\PointRunner.exe` and the second to compile and run the default tests. The execution policy applies only to each PowerShell process.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\src\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1
```

- `EngineTests` simulates clicks to check ordering, delays, pause and resume, and error reporting when stopped during a partial send. `PlanTests` checks editing, persistence, migration and recovery using a temporary directory. Both suites are suitable for Windows CI.
- For optional desktop tests, keep the desktop unlocked and avoid switching windows. The following command runs the default suites, then `WindowTests`, `WeixinLayersTests`, `Smoke` and `BoundSmoke`.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1 -Interactive
```

Desktop tests cover a single paint layer, overlapping transparent controls, hotkey conflicts and error reporting. They open their own windows and simulate input without controlling the system pointer or requiring a Weixin account. `BoundSmoke` uses `WindowTests.exe` as its target. Test executables, temporary files and UI screenshots stay in `bin\test\`. The tests leave your own `plans.xml` untouched.

## 发布包和校验值 / Package and checksum

在仓库根目录运行打包脚本。它会重新编译程序，运行两组默认测试，然后按明确的文件清单生成 ZIP 和 SHA-256 校验值。不会打包本地方案或测试输出。

Run the packaging script at the repository root. It rebuilds the app, runs both default suites, and packages only the listed files. User plans and test output are excluded.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Package.ps1
~~~

下载发行包时，把 ZIP 和同一版本的 `SHA256SUMS.txt` 放在同一个文件夹，在该目录运行以下命令。输出 `True` 表示校验值相符。

For a downloaded release, put the ZIP and its matching checksum file in one folder. Run the following there. A result of `True` means the hashes match.

~~~powershell
$expected = ((Get-Content -LiteralPath .\SHA256SUMS.txt -TotalCount 1) -split '\s+')[0]
(Get-FileHash -Algorithm SHA256 -LiteralPath .\PointRunner-v1.0.0-windows.zip).Hash -eq $expected
~~~

发行包未签名。校验值可用于检查下载完整性。旧版编译器及 ZIP 时间戳会影响构建结果，独立构建的文件哈希可能不同。

The executable is unsigned. The checksum checks the downloaded archive. Compiler metadata and ZIP timestamps can change, so an independent build may have a different hash.
