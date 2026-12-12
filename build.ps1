# Compila PayNTune.exe (Pay 'n' Tune) usando o compilador C# que ja vem no Windows (.NET Framework 4.x)
param([string]$Manifest = "$PSScriptRoot\src\app.manifest", [string]$Out = "$PSScriptRoot\PayNTune.exe")
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path "$PSScriptRoot\src\app.ico")) { & "$PSScriptRoot\make-icon.ps1" }
& $csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/win32manifest:$Manifest" "/win32icon:$PSScriptRoot\src\app.ico" "/out:$Out" `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.Management.dll /r:System.ServiceProcess.dll /r:Microsoft.VisualBasic.dll `
  "$PSScriptRoot\src\Program.cs" "$PSScriptRoot\src\Ui.cs"
if ($LASTEXITCODE -eq 0) { Write-Host "OK: $Out" } else { Write-Host "Falha na compilacao"; exit 1 }
