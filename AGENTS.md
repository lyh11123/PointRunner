# PointRunner · 多点连点器

## 开发 / Development

- 在独立分支完成单一改动，先检查现有差异。请勿覆盖用户改动。Work on a focused branch and preserve existing changes.
- 先用失败的回归测试复现行为，再修复并运行相关套件。Start with a failing behavior test, fix it and run the relevant suites.
- Windows 使用 C# 5、WPF 与 .NET Framework 4.8。新增源文件须列入 `src/Build.ps1`。Keep C# 5 compatibility and add new source files to the explicit build list.
- 后台任务只向已绑定窗口发送消息。保留可用的全停键（默认 F9），目标失效时仅暂停该任务。Background jobs use their bound window only. Keep an active emergency stop shortcut (default F9) and pause only the affected job on target loss.

## 验证 / Verification

- Windows 根目录执行 `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\Test.ps1`。界面改动还需在可交互桌面追加 `-Interactive`。Use the dedicated test windows for UI changes. Keep real input, accounts and personal plans out of tests.
- Android 使用 `android/Verify.ps1`，参考 [构建说明](android/BUILD.md)。Use temporary signing keys. Distinguish framework tests from gesture delivery on a device.
- 用户文档保持中英一致。按 [第三方声明](THIRD_PARTY_NOTICES.md) 记录外部材料的来源和许可。请勿提交或发布密钥、方案、快捷键设置、个人截图和本地工具。Keep documentation bilingual and credit reused material. Exclude secrets, plans, shortcut files, personal screenshots and local tools from Git and releases.
