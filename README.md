# Council

**让 ChatGPT 起草，让 DeepSeek 挑错。全程在同一个群里。**

A Windows workspace for ChatGPT, Grok, Doubao and DeepSeek. Ask one assistant to draft, invite another to review, and save just the reply you want to keep.

[Windows 便携版与更新记录](https://github.com/fengjiyuan2020-ux/Council/releases) · [免安装演示](#demo) · [English](#english) · [Windows 构建](#build) · [开发计划](ROADMAP.md) · [反馈问题](https://github.com/fengjiyuan2020-ux/Council/issues/new)

![Council 中文界面演示：用户点名 ChatGPT，ChatGPT 邀请 DeepSeek 改写开场白，群聊显示两条回复。](council-preview.png)

*截图来自离线演示，内容为预设示例。桌面版 2.0.3 已通过本地离线检查，界面为简体中文。*

<a id="demo"></a>
## 30 秒体验，无需账号

1. [下载源码 ZIP](https://github.com/fengjiyuan2020-ux/Council/archive/refs/heads/main.zip)，解压后用 Chrome 或 Edge 打开 `ui/index.html`。
2. 观察演示群从第一条提问到 **2/2** 的接力过程。点「重播示例」可再看一次。
3. 右键你喜欢的回复，点「保存为成果」，再打开左侧成果中心。只有你挑选的内容会出现在那里。

演示使用预设回复，不调用模型。可以试试私聊、群聊和任务收录。刷新页面会清空演示数据。真实收发需要运行 Windows 客户端。

## 2.0.3 工作流

每位成员默认走网页版，资料页可单独启用按量计费的 API。付费通道只在本次运行生效。ChatGPT 可额外选择订阅授权。

从私聊右上角打开 AI 资料，选择该账号可用的模型或模式。ChatGPT 还可按支持范围选择推理强度。右键查看派发明细，核对请求和服务端回执。网页接入显示官网模式。

右键消息可引用、复制、保存成果或收录知识。群聊和项目可解散并恢复。网页对话按成员和会话复用，桌面额度读取为实验功能。

在群聊工具栏打开「协作」，设置分工和调用上限。任务中心可定时派发，成果中心可退回修改、验收和导出。记忆中心支持按会话授权检索和本机备份。详见 [使用说明](使用说明.txt)。

## 一次讨论，三种用法

| 你想做什么 | 在 Council 里怎么做 |
| --- | --- |
| 只找一位助手 | 打开私聊，或在群里输入 `@Grok 请想三个标题` |
| 让另一位助手接手 | 输入 `@ChatGPT 写一段发布说明，结尾请点名 DeepSeek 检查遗漏`。回复中出现有效的 `@DeepSeek` 后，Council 会发起接话 |
| 留下结论 | 右键自己的问题设为任务，把选中的答复保存为成果，之后可跳回原消息或导出文本 |

**发送范围**　自由讨论模式不点名时，消息发给群内成员。点名限制首轮接收人，后续仍可能触发其他成员。每位成员每轮最多自动接话一次。群聊与多人项目会共享近期记录，默认三轮，可调整为 0–6 轮，长文可能截取。请用私聊处理不适合跨平台共享的内容。

<a id="build"></a>
## Windows 构建

需要 Windows x64、.NET Framework 4.8、[WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) 和 [Microsoft.Web.WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2/)。下载 NuGet 包后解压，确保目录下有 `lib/net462` 和 `runtimes/win-x64/native`。在仓库根目录运行 PowerShell，将示例路径换成本机 SDK 的解压目录。

```powershell
.\build.ps1 -SdkDir 'C:\SDK\Microsoft.Web.WebView2'
.\Council.exe
```

首次启动先进入「接入中心」，按需登录并检测。保留同目录的 ui、src 和构建生成的 DLL。项目不附带账号、密钥或第三方二进制文件。

### 本地验证

```powershell
# UI tests require Node.js 22+. No npm install.
node src/test.cjs
# Run the desktop check after building.
$p = Start-Process .\Council.exe -ArgumentList '--check' -Wait -PassThru
$p.ExitCode
```

退出码 0 表示模拟页面自检通过。线上登录和模型可用性需单独确认。

## 使用前请了解

- **账号与用量**　默认使用内嵌网页。ChatGPT 也可选择订阅授权。手动启用 API 后，私聊、明确点名和手动派发可能产生独立费用。实际使用受服务条款、可用区域和账号额度约束。每次接话可能消耗额度，Council 不保证免费或实时读取余额。
- **数据**　聊天与草稿保存在本机，未单独加密。真实发送会把问题、相关上下文和启用的记忆传给对应服务。请勿分享 `%LOCALAPPDATA%\CouncilDesktop` 或把凭据放进消息。
- **已知问题**　网页改版可能影响回读。遇到「待核对」请对照原文。官网模式、模型回执和额度的可见性取决于平台。详见[离线测试记录](测试记录.txt)。
- **能力边界**　点名是消息转发。收到一条回复不能证明后台任务已执行或文件已交付。本项目独立开发，与上述服务商无隶属关系。

<a id="english"></a>
## English

**Try it without an account.** [Download the ZIP](https://github.com/fengjiyuan2020-ux/Council/archive/refs/heads/main.zip), extract it, and open `ui/index.html` in Chrome or Edge. Watch a scripted handoff between two assistants. Right-click a reply and select **保存为成果** to keep a reply or **重播示例** to replay. Refresh to reset. The demo makes no model calls. The current UI is in Simplified Chinese.

**For live chats**, download the [Windows release](https://github.com/fengjiyuan2020-ux/Council/releases) or build the [Windows client](#build) with .NET Framework 4.8, WebView2 Runtime and the unpacked WebView2 SDK. Sign in under **接入**. Web mode is the default. API use is opt-in per assistant and may incur separate charges. Group mentions can trigger additional requests. Recent group messages and enabled memories may reach multiple providers. Usage limits apply. Local chat history is not separately encrypted.

## 参与测试 · Feedback

最有帮助的反馈是一条可复现的问题。[提交 Issue](https://github.com/fengjiyuan2020-ux/Council/issues/new) 时请写明系统版本、演示或桌面模式、操作步骤、预期和实际结果。请用虚构对话复现，隐藏账号、密钥和个人数据。

If Council saves you a copy-and-paste step, **star the project** to find it again. Bug reports in Chinese or English are welcome.
