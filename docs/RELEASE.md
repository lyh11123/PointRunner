# 发布与校验 / Release and verification

## 选择下载文件 / Choose a download

在 [v1.2.0 发布页](https://github.com/lyh11123/PointRunner/releases/tag/v1.2.0)选择对应平台的文件，再下载同页的 `SHA256SUMS.txt`。GitHub 自动生成的 Source code 压缩包供开发者使用。

Select a platform file on the [v1.2.0 release page](https://github.com/lyh11123/PointRunner/releases/tag/v1.2.0) and get `SHA256SUMS.txt` from the same page. GitHub's generated Source code archives are for developers.

| 文件 / File | 用途 / Use |
| --- | --- |
| [PointRunner-v1.2.0-windows.zip](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-v1.2.0-windows.zip) | Windows 10 / 11。解压到可写目录，运行未签名的 `PointRunner.exe`。 / Extract to a writable folder and run the unsigned portable executable. |
| [PointRunner-android-v0.1.0.apk](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/PointRunner-android-v0.1.0.apk) | Android 8.0+。沿用 [0.1.0 签名预览版](../android/README.md)，仅限前台点按，尚未验证实体手机。 / The [original signed preview](../android/README.md#english) supports foreground taps. Physical phones remain untested. |
| [SHA256SUMS.txt](https://github.com/lyh11123/PointRunner/releases/download/v1.2.0/SHA256SUMS.txt) | 两个文件的校验值。 / Checksums for both downloads. |

## 校验下载 / Verify downloads

在下载目录的 PowerShell 中运行以下命令。只下载一个平台时可在第一行改成对应文件名。出现错误时暂停安装，重新核对版本和下载来源。校验值只能检查文件与清单是否一致。

Run this in PowerShell in your download folder. For one platform, keep only its filename on the first line. If verification fails, check the version and source before installing. A matching checksum establishes consistency with the manifest.

```powershell
$files = 'PointRunner-v1.2.0-windows.zip', 'PointRunner-android-v0.1.0.apk'
$lines = Get-Content -LiteralPath .\SHA256SUMS.txt -ErrorAction Stop
foreach ($file in $files) {
    $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256 -ErrorAction Stop).Hash
    if ($lines -notcontains "$hash  $file") { throw "Checksum mismatch for $file" }
    Write-Host "PASS $file"
}
```

## 维护者发布流程 / Maintainer workflow

1. 从独立分支提交 PR，列出测试结果和未验证项。同步两份 README 的版本、下载链接和更新记录。按[测试指南](BUILD.md)复核热键冲突、恢复默认、全停和多任务，再检查 Windows 与 Android 自动测试。
2. 合并后在干净的发布提交上构建。准备 [Android 原版 APK](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk)，放在仓库上一级目录。运行下方脚本。脚本先校验 APK 固定哈希，再执行 Windows 构建、非交互测试和 ZIP 检查。它拒绝非空目录，不会发布到网络。
3. 在 GitHub 上创建指向该提交的 `v1.2.0` 草稿。仅添加上表三个文件，分别说明 Windows 更新和 Android 预览版的限制。排除个人方案、快捷键设置、测试 APK、密钥、截图和日志。保留历史标签及旧版合集。
4. 核对草稿中的文件和标签后发布。将两个附件及清单重新下载到新目录，用上面的命令复核。确认中英文首页可以直达两个附件。

1. Open a focused PR. Record test results and gaps. Check both READMEs, versioned links and the changelog. Follow the [test guide](BUILD.md#english) to exercise shortcut conflicts, reset, emergency stop and parallel tasks. Review both platform checks.
2. Build from a clean checkout of the merged commit. Put the [original Android APK](https://github.com/lyh11123/PointRunner/releases/download/android-v0.1.0/PointRunner-android-v0.1.0.apk) in the parent directory of the checkout and run the command below. It checks the pinned APK digest, builds Windows, runs non-interactive tests and validates the ZIP. It refuses a nonempty destination and has no upload step.
3. Draft a GitHub release tagged `v1.2.0` at that commit. Attach only the three files in the table. Describe Windows changes and Android preview limits separately. Exclude local plans, shortcut settings, test APKs, keys, screenshots and logs. Keep older tags and bundles intact.
4. Check the draft assets and tag before publishing. Download all three files to a fresh folder and repeat the verification above. Check both direct links in both READMEs.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\New-Release.ps1 -AndroidApk ..\PointRunner-android-v0.1.0.apk -OutDir .\dist\v1.2.0
```

**下次更换 Android 包时**，先按[安卓测试指南](../android/TESTING.md)验证新包并核对签名证书，再同步更新两个校验脚本中的 APK 文件名、打包脚本中的固定哈希及双语下载链接。临时签名的测试包只用于验证。

**For a future Android update**, follow the [Android test guide](../android/TESTING.md) and verify the signer certificate. Update the APK name in both release scripts, the pinned digest in the staging script and both sets of download links. Keep temporary signing keys and their builds confined to testing.
