# PointRunner · Android 9 离线演示 / Offline demo

在 Windows 上用两个按钮试用多点点击。两轮完成后，独立测试应用应显示 `Received: ABAB`。

Try two tap positions on Windows. After two rounds the separate test app should show `Received: ABAB`.

## 所需文件与环境 / Requirements

- Windows x64，PowerShell 5.1 或 7，自带的 `tar.exe`，以及已启用的 [Windows 虚拟机监控程序平台 / Windows Hypervisor Platform (WHPX)](https://www.qemu.org/docs/master/system/whpx.html)。虚拟机使用 2 个虚拟 CPU 和 3072 MB 内存。
  Windows x64, PowerShell 5.1 or 7, Windows `tar.exe` and WHPX enabled. The VM uses two virtual CPUs and 3072 MB of RAM.
- [QEMU for Windows x64](https://www.qemu.org/download/#windows) 需支持 WHPX 和 SDL。保留 `qemu-system-x86_64.exe` 旁的 `share` 文件夹和 DLL。
  Use a QEMU build with WHPX and SDL. Keep the `share` directory and DLLs beside the executable.
- [Android-x86 9.0-r2 官方发布页 / Official release](https://www.android-x86.org/releases/releasenote-9-0-r2.html) · 选择标准 64 位镜像 `android-x86_64-9.0-r2.iso`。下表中的镜像 SHA-256 由项目在核对官方 SHA-1 后计算。
  Use the standard 64-bit ISO. The project checked its SHA-1 against the release page and calculated the SHA-256 below.

| 文件 / File | 脚本校验的 SHA-256 / SHA-256 enforced by the script |
| --- | --- |
| `android-x86_64-9.0-r2.iso` | `f7eb8fc56f29ad5432335dc054183acf086c539f3990f0b6e9ff58bd6df4604e` |
| [PointRunner-android-v0.1.0.apk](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk) | `e6bad6e2a31d52a733300ab390afc1dc3064fc525331cf58470b3e055bcc96a5` |

请自行准备 QEMU 和 ISO。项目不附带这些文件，脚本不下载或安装软件。测试应用可自行构建，脚本只检查其 APK 结构。请使用可信的文件。

Supply QEMU and the ISO separately. The project excludes both, and the script downloads and installs nothing. Use trusted files. The fixture may be built locally, so the script checks only its APK structure.

## 启动 / Launch

解压 `PointRunner-bundle-v1.0.0.zip`，在包含 `Source` 和 `Android` 的 `PointRunner` 目录打开 PowerShell，按实际位置替换前两行的路径。

Extract the bundle. Open PowerShell in the `PointRunner` folder containing `Source` and `Android`. Adjust the first two paths.

```powershell
$iso = 'C:\VM\android-x86_64-9.0-r2.iso'
$qemu = 'C:\Program Files\qemu\qemu-system-x86_64.exe'
$demo = '.\Source\android\demo\Start-Demo.ps1'
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File $demo -IsoPath $iso -QemuPath $qemu -PrepareOnly
```

`-PrepareOnly` 检查文件、提取启动文件并清理临时目录，全程不启动 QEMU。它无法验证 WHPX 或图形窗口。准备成功后，运行下一条命令打开模拟器。

`-PrepareOnly` checks the files, extracts the boot files and cleans up without launching QEMU. It cannot test WHPX or graphics. After it succeeds, run the following command to open the emulator.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File $demo -IsoPath $iso -QemuPath $qemu
```

**从源码仓库运行 / From a source checkout**

在仓库根目录运行以下命令，沿用上面的 `$iso` 和 `$qemu`，另行指定发布版 APK 和[自行构建的测试应用](../BUILD.md)。去掉 `-PrepareOnly` 即可启动。

From the repository root, reuse `$iso` and `$qemu`. Supply the published app and a [locally built fixture](../BUILD.md). Remove `-PrepareOnly` to launch.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\android\demo\Start-Demo.ps1 `
    -IsoPath $iso -QemuPath $qemu -AppApk 'C:\VM\PointRunner-android-v0.1.0.apk' `
    -FixtureApk '.\android\build\Fixture.apk' -PrepareOnly
```

## 在虚拟机中试用

1. 出现 **Select a Home app** 时，选 **Quickstep → Always**。从桌面向上滑动打开应用列表，进入 **Files**，从侧栏打开 USB 存储设备。
2. 依次安装 `Fixture.apk` 和 `PointRunner.apk`。若 Android 提示安装来源受限，仅在本次虚拟机内点 **Settings → Allow from this source**，返回继续安装。装完可关闭此选项。
3. 打开 **PointRunner**，阅读权限说明。愿意授权时，点 **Enable accessibility → Open settings**，在系统无障碍设置中启用 **PointRunner**。返回应用点 **Show toolbar**。
4. 打开 **PointRunner Fixture**，拖动悬浮条顶部计数区，让它避开按钮。依次点 **Pick → A → Pick → B**。取点时，`Received:` 后应保持空白。
5. 点 **Edit**，将 **Rounds** 从 1 加到 2，点 **Done → Start**。检查测试页是否显示 `Received: ABAB`。点 **Stop** 停止，点 **Hide** 收起并清空点位。

## Try it in the VM

1. At **Select a Home app**, choose **Quickstep → Always**. Swipe up, open **Files** and select the USB drive in the sidebar.
2. Install `Fixture.apk` and then `PointRunner.apk`. If prompted, use **Settings → Allow from this source** inside the disposable VM, then go back to finish installation. You can switch it off afterwards.
3. Open **PointRunner** and read the disclosure. If you agree, choose **Enable accessibility → Open settings** and enable **PointRunner** in Accessibility. Go back and tap **Show toolbar**.
4. Open **PointRunner Fixture**. Drag the toolbar counter away from the buttons. Tap **Pick → A → Pick → B**. The `Received:` field should still be empty.
5. Tap **Edit**, increase **Rounds** from 1 to 2, then tap **Done → Start**. Check for `Received: ABAB` in the fixture. **Stop** ends playback. **Hide** clears the points and closes the toolbar.

## 结束演示 / Exit

虚拟机无网卡、无持久化硬盘。只读虚拟 U 盘仅包含两个 APK 副本。请勿登录个人账号。关闭 QEMU 窗口，等待 PowerShell 清理临时目录。下次启动需重新安装并授权。

The VM has no network adapter or persistent disk. Its read-only USB drive holds only the two APK copies. Keep personal accounts out of the demo. Close QEMU and wait for PowerShell to clean up. Each session requires fresh installation and consent.

[应用说明 / App guide](../README.md) · [测试记录 / Test results](../TESTING.md)
