param([string]$SdkDir = $env:WEBVIEW2_SDK)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
if (!$SdkDir) { throw 'Specify -SdkDir with the extracted Microsoft.Web.WebView2 NuGet package root.' }
foreach ($file in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll') {
    Copy-Item -LiteralPath (Join-Path $SdkDir "lib\net462\$file") -Destination . -Force
}
Copy-Item -LiteralPath (Join-Path $SdkDir 'runtimes\win-x64\native\WebView2Loader.dll') -Destination . -Force
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /win32manifest:src\Council.manifest /codepage:65001 /platform:x64 /target:winexe /main:Desktop /out:Council.exe /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" /r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" /r:System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Security.dll,System.Net.Http.dll,System.Web.dll,System.Web.Extensions.dll,Microsoft.Web.WebView2.Core.dll,Microsoft.Web.WebView2.WinForms.dll src\Connect.cs src\Session.cs src\Gpt.cs src\Desktop.cs src\Workspace.cs src\Usage.cs src\Models.cs src\Api.cs
if($LASTEXITCODE){throw "Compile failed"}

