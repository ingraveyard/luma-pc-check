Set-Location $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /out:Luma-PC-Check.exe /resource:profile.png,profile.png /resource:mascot.png,mascot.png /resource:media.html,media.html /r:System.Web.Extensions.dll /r:System.Management.dll Luma.cs Drivers.cs DiagnosticsReport.cs

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
