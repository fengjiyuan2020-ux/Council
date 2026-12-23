# Council

Windows 桌面多 AI 工作台，支持私聊、群聊、项目、可选记忆、手动任务与成果收录。当前为 1.0 修复基线。

## 构建与测试

使用 Windows x64、.NET Framework 4.8、WebView2 Runtime。将 Microsoft.Web.WebView2 NuGet 包解压到本机，确认包含 lib/net462 及 runtimes/win-x64/native。测试使用 Node.js 22 或更高版本。在仓库根目录运行以下 PowerShell 命令。

~~~powershell
node src/test.cjs
.\build.ps1 -SdkDir 'C:\SDK\Microsoft.Web.WebView2'
$p = Start-Process .\Council.exe -ArgumentList '--check' -Wait -PassThru
$p.ExitCode
~~~

退出码 0 表示本地自检通过。自检采用模拟页面，不验证线上账号或实际模型。启动 Council.exe 时保留同目录的 ui 和 src 文件夹。第三方 DLL 由用户本地提供。

## 边界

- ChatGPT 使用账号授权。Grok、豆包和 DeepSeek 通过 WebView2 交互。网页变化、登录失效或配额限制可能导致收发失败。接入前请核对服务条款和账户用量。
- 群聊与多人项目会向接收方发送近期对话及启用的记忆。AI 点名可能触发额外请求，每个接收方每轮最多一次自动接话。长消息可能截取。请勿输入密钥或未经授权的材料。
- 本地配置位于 %LOCALAPPDATA%\CouncilDesktop。登录凭据使用 Windows 用户级保护。聊天和草稿未单独加密。不要提交或共享本地数据目录。
- 网页回读仍需核对。已知问题包括最小化恢复白屏、额度状态不完整、网页响应等待较长。参见 [开发路线](ROADMAP.md)。
