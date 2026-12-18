# 代码签名政策（Code Signing Policy）

最后更新：2026-12-18

## 项目

- 项目名称：WallpaperGuard
- 源代码仓库：https://github.com/exmax27/WallpaperGuard
- 维护者：exmax27
- 许可证：MIT（见 [LICENSE](LICENSE)）

## 签名范围

本政策适用于发布到 GitHub Releases 的 Windows 构建产物：

- `dist/WallpaperGuard.exe`
- `installer/WallpaperGuard-Setup-<version>.exe`
- `installer/WallpaperGuard-Setup-<version>-selfcontained.exe`

安装包内包含的主程序与卸载器由同一构建流程产出，随对应安装包一并签名。

## 构建来源

- 所有发布产物都从本仓库公开的源码通过 GitHub Actions 自动构建，工作流为 [`.github/workflows/build.yml`](.github/workflows/build.yml)。
- 构建使用 .NET 8 SDK；项目不引用第三方 NuGet 包。
- 构建工作流先编译 App 与 SelfTest，运行与环境无关的文案/命令行自检，再发布主程序并生成框架依赖与自包含两种安装包。
- 签名请求必须对应已提交到仓库的 commit 和明确的版本标签；不会签名来源不明的二进制文件或第三方程序。

## 签名方式

- 申请通过后，使用 **SignPath Foundation** 通过 SignPath.io 提供的开源项目代码签名证书。
- 证书私钥由 SignPath.io 托管在硬件安全模块（HSM）中，不进入本仓库、构建产物或 GitHub Actions 的普通密钥变量。
- 构建工作流生成产物后提交 SignPath 签名请求；签名请求按 SignPath 策略由项目维护者人工审批后执行，再下载已签名产物发布。
- 签名采用 SHA-256 摘要与可信时间戳；未签名的候选构建不会被当作正式发布物。
- 当前状态（2026-12-18）：正在准备 SignPath Foundation 申请，尚未接入签名服务；当前仓库产出的安装包仍是未签名构建。接入成功后会更新本节并注明生效日期。

## 审批与发布

- 只有仓库维护者可以发起和批准正式版本的签名请求。
- 每个正式版本都必须经过人工审批，且使用从仓库源码可复现的构建流程。
- 测试构建、未合并代码、第三方二进制文件和来源不明的文件不予签名。
- 正式发布在 GitHub Releases 中提供 SHA-256 校验值，并可通过下面的方式验证签名。

## 签名验证

在 Windows 上下载正式发布物后，可运行：

```powershell
# 查看 Authenticode 状态与签名者
Get-AuthenticodeSignature .\WallpaperGuard-Setup-<version>.exe | Format-List Status, SignerCertificate, TimeStamperCertificate

# 严格校验（需要 Windows SDK 的 signtool.exe）
signtool verify /pa /v .\WallpaperGuard-Setup-<version>.exe

# 核对发布页公布的 SHA-256
Get-FileHash .\WallpaperGuard-Setup-<version>.exe -Algorithm SHA256
```

接入 SignPath Foundation 后，预期签名者主体为 **SignPath Foundation**，状态应为 `Valid`。签名不代表项目对使用场景作出担保；MIT 许可证仍适用。
