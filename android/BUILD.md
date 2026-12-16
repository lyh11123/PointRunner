# PointRunner 构建指南 / Build guide

## 1. 准备工具 / Prepare tools

在 Windows x64 上，用 PowerShell 5.1 或 7 从仓库的 `android` 目录运行。为工具选择仓库外的独立可写目录。脚本无需管理员权限，不改系统 PATH。首次运行需联网下载约 405 MB。脚本校验六个包的 SHA-256，解压 JDK、Maven 和 AAPT2，再校验可执行文件。遇到哈希不符时会停止，请换用新的空目录。

Run from the repository’s `android` directory on Windows x64 in PowerShell 5.1 or 7. Choose a dedicated writable directory outside the checkout. Setup needs no administrator access or system PATH changes. The first run downloads about 405 MB. It checks SHA-256 for six archives, extracts the JDK, Maven and AAPT2, and verifies the tool executables. A mismatch stops setup. Use a fresh directory if this happens.

```powershell
$tools = Join-Path $env:LOCALAPPDATA 'PointRunner-tools'
.\Prepare-Tools.ps1 -Tools $tools
```

已有缓存时可加 `-Offline`。保留原始 ZIP 和 JAR。Temurin 压缩包在缓存中名为 `jdk.zip`。

Use `-Offline` to prepare tools from a populated cache. Keep the ZIP and JAR files, including the Temurin archive saved as `jdk.zip`.

## 2. 本地测试 / Local tests

从 `android` 目录运行下列命令，可复现 GitHub Actions 的 Android 检查。脚本校验工具，运行单元测试和 Robolectric 测试，再用两个独立的临时密钥分别构建并校验应用和测试页。结束时删除临时密钥和 APK。工具和 Maven 依赖都已缓存时可加 `-Offline`。

Run this command from `android` to repeat the Android checks from GitHub Actions. It verifies the tools, runs the core and Robolectric tests, then builds and verifies the app and fixture using separate temporary keys. It deletes the keys and APKs on exit. Add `-Offline` once both the tools and Maven dependencies are cached.

```powershell
.\Verify.ps1 -Tools $tools
```

也可单独运行测试。 / To run the tests separately, use the commands below.

```powershell
.\Test.ps1 -Jdk (Join-Path $tools 'jdk')
.\test\robo\Run.ps1 -Kit $tools
```

第一条运行 Java 单元测试。第二条用 Maven 下载 Robolectric 的额外依赖并在 JVM 中模拟 Android 15。缓存位于工具目录的 `robo-wip`，后续可为第二条加 `-Offline`。这些测试不连接手机，无法验证真机上的权限和触摸行为。

The first command runs Java unit tests. The second uses Maven to fetch additional Robolectric dependencies and simulate Android 15 on the JVM. Its cache lives under `robo-wip` in the tools directory. Add `-Offline` to the second command once cached. Neither test connects to a phone. Device permissions and physical touch behavior require separate testing.

## 3. 创建个人签名密钥 / Create your signing key

首次构建时用 [JDK keytool](https://docs.oracle.com/en/java/javase/17/docs/specs/man/keytool.html) 创建自己的 PKCS12 密钥库。请使用同一个密钥库和私钥密码，并妥善备份。再次构建时复用密钥，跳过生成命令。按 [Android 签名指南](https://developer.android.com/studio/publish/app-signing) 保管密钥。个人证书签名的包通常无法覆盖其他证书签名的同名应用。

Create your own PKCS12 keystore once with [JDK keytool](https://docs.oracle.com/en/java/javase/17/docs/specs/man/keytool.html). Use the same password for the key and store. Back it up privately and reuse it for later builds. See [Android app signing](https://developer.android.com/studio/publish/app-signing). A personal signature generally cannot update an installation signed by a different key.

```powershell
$target = 'App'
$keys = Join-Path $env:USERPROFILE 'PointRunner-keys'
[void][IO.Directory]::CreateDirectory($keys)
$store = Join-Path $keys "$target.p12"
if (!(Test-Path -LiteralPath $store)) {
    & "$tools\jdk\bin\keytool.exe" -genkeypair -alias pointrunner -keystore $store `
        -storetype PKCS12 -keyalg RSA -keysize 3072 -validity 10000 -dname "CN=PointRunner $target"
    if ($LASTEXITCODE) { throw 'keytool failed' }
}
```

## 4. 构建与校验 / Build and verify

在同一 PowerShell 窗口运行。密码仅通过当前进程的环境变量交给签名工具。请勿将密码、密钥库或工具缓存提交到仓库。

Continue in the same PowerShell window. The signing helper reads the password from the process environment. Keep credentials, keystores and tool caches outside version control.

```powershell
$secret = Read-Host 'Keystore password' -AsSecureString
try {
    $env:POINTRUNNER_STORE_PASS = [Net.NetworkCredential]::new('', $secret).Password
    .\Build.ps1 -Tools $tools -Target $target -Store $store
} finally {
    Remove-Item Env:POINTRUNNER_STORE_PASS -ErrorAction SilentlyContinue
    $secret.Dispose()
}
```

输出为 `build\PointRunner.apk`。如需测试用的 A/B 按钮应用，请将第 3 步的 `$target` 改成 `'Fixture'`，再次执行第 3、4 步，生成独立的测试密钥和 `build\Fixture.apk`。可用 `-OutDir` 指定输出目录。脚本验证 APK v2/v3 签名、证书及资源表对齐，最低 API 26，目标 API 35。

The app is written to `build\PointRunner.apk`. For the A/B button test app, set `$target` to `'Fixture'` and repeat steps 3 and 4 to use a separate test key and produce `build\Fixture.apk`. Pass `-OutDir` to choose another output directory. The build verifies APK v2/v3 signatures, the signer certificate and resource table alignment. Minimum API 26, target API 35.

## 工具来源 / Tool sources

本仓库不分发第三方工具或签名密钥。各工具按上游许可使用。下载地址与 SHA-256 见 [Prepare-Tools.ps1](Prepare-Tools.ps1)。Maven 仅供 Robolectric 测试使用。

Third-party tools and signing keys are excluded from distribution. Upstream licenses apply. [Prepare-Tools.ps1](Prepare-Tools.ps1) lists the exact URLs and SHA-256 hashes. Maven is used only by the Robolectric tests.

- [Temurin 17.0.21.1+2](https://github.com/adoptium/temurin17-binaries/releases/tag/jdk-17.0.21.1%2B2) · [Android 15 android-all](https://repo.maven.apache.org/maven2/org/robolectric/android-all/15-robolectric-12650502/)
- [AAPT2](https://developer.android.com/tools/aapt2) · [D8 / R8](https://developer.android.com/tools/d8) · [apksig](https://android.googlesource.com/platform/tools/apksig/)
- [Maven 3.9.11](https://repo.maven.apache.org/maven2/org/apache/maven/apache-maven/3.9.11/) · [Robolectric](https://robolectric.org/)
