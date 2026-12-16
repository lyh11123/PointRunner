# PointRunner · 多点连点器 | Complete project bundle

[下载完整包 / Download ZIP](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/PointRunner-bundle-v1.0.0.zip) · [SHA-256](https://github.com/lyh11123/PointRunner/releases/download/bundle-v1.0.0/SHA256SUMS.txt) · [源码 / Source](https://github.com/lyh11123/PointRunner/tree/bundle-v1.0.0) · [MIT](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/LICENSE)

## 下载后怎么用

先核对下载文件的 SHA-256，解压到可写目录。下列路径均从解压后的 `PointRunner` 文件夹开始。只需使用所选平台的文件。

| 用途 | 路径 | 第一次使用 |
| --- | --- | --- |
| Windows 10 / 11 | `Windows\PointRunner.exe` | 正式版 v1.0.0，免安装，未签名。点「绑定并取点」，首次按 F6 绑定，之后按 F6 取点。F9 退出取点。先选一轮，F8 启动或暂停，F9 停止。 |
| Android 8.0 及以上 | `Android\PointRunner-android-v0.1.0.apk` | 签名预览版，仅前台点按。阅读权限说明后自行决定是否启用无障碍服务。详见[安卓指南](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/README.md)。 |
| 可选的模拟器练习 | `Android\Fixture.apk` | 在一次性虚拟机内安装测试页和应用，依次记录 A、B，设为 2 轮，核对是否显示 ABAB。测试页单独签名，无需装到日常使用的手机。 |
| 开发与复测 | `Source\` | 含两端源码、测试、双语文档、CI 配置和许可证。入口为 `Source\README.md`。 |

模拟器练习需要另备 QEMU 和指定 Android-x86 镜像。[演示指南](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/demo/README.md)与启动脚本在 `Source\android\demo\`。工具链、系统镜像、个人方案和私钥均不随包分发。Android 预览版尚未经过实体手机验证。请避开付款、发送、删除等按钮。

## Quick start

Verify the ZIP before extracting it into a writable directory. Paths below start in the extracted `PointRunner` directory. Pick the platform you need.

- **Windows 10 / 11** — Run `Windows\PointRunner.exe` (portable, unsigned v1.0.0). Start binding. Press F6 to bind, then F6 per position. F9 ends picking. Try one round with F8 to run or pause and F9 to stop.
- **Android 8.0+** — Install `Android\PointRunner-android-v0.1.0.apk` for the signed foreground-only preview. Review the [accessibility instructions](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/README.md#english) before enabling the service. No physical phone has been tested. Avoid sending, payment and delete controls.
- **Optional VM practice** — Install the app and separately signed `Android\Fixture.apk` in a disposable VM. Pick A and B, set two rounds and check for ABAB. See the [VM guide](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/demo/README.md) under `Source\android\demo\`. Supply your own QEMU and Android-x86 image.
- **Development** — Start at `Source\README.en.md` for code, tests, bilingual docs, workflows and licensing. Toolchains, system images, personal plans and private keys are excluded.

## 核对下载 / Check the download

将发行页的 ZIP 和同一页的 `SHA256SUMS.txt` 放到同一个空目录，在该目录打开 PowerShell。结果应为 `True`。解压后包内另有逐文件清单 `SHA256SUMS.txt` 和源码提交号 `REVISION.txt`。

Put the ZIP and the release's external `SHA256SUMS.txt` together in an empty folder. Run this in PowerShell there and expect `True`. A separate per-file manifest and `REVISION.txt` are inside the ZIP.

```powershell
$name = 'PointRunner-bundle-v1.0.0.zip'
$expected = (Get-Content -LiteralPath .\SHA256SUMS.txt -TotalCount 1) -split '\s+'
($expected[1] -eq $name) -and ((Get-FileHash -Algorithm SHA256 -LiteralPath $name).Hash -eq $expected[0])
```

## 重新打包 / Repackage

从 Git 仓库检出 `bundle-v1.0.0`，在仓库根目录调用下列命令。使用[原 Windows ZIP](https://github.com/lyh11123/PointRunner/releases/tag/v1.0.0)、[原安卓 APK](https://github.com/lyh11123/PointRunner/releases/tag/android-v0.1.0)和本完整包中的测试 APK。脚本核对三者哈希，从 Git 的 HEAD 提取已提交文件，拒绝覆盖已有结果。自建测试包可按[安卓构建指南](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/BUILD.md)另行生成，签名与哈希会不同。

Check out `bundle-v1.0.0` in a Git clone. From its root, supply the original Windows ZIP, Android APK and the fixture from this bundle. The script checks all three hashes, exports tracked files at HEAD and requires a fresh output directory. A [self-built fixture](https://github.com/lyh11123/PointRunner/blob/bundle-v1.0.0/android/BUILD.md) will have a different signature and hash.

```powershell
.\scripts\New-Bundle.ps1 -WindowsZip .\PointRunner-v1.0.0-windows.zip -AndroidApk .\PointRunner-android-v0.1.0.apk -FixtureApk .\Fixture.apk -OutputDirectory .\dist\bundle
```
