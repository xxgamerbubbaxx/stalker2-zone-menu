# Builds ZoneMenu.exe using the C# compiler included with Windows.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize `
    "/out:$root\ZoneMenu.exe" "/win32manifest:$PSScriptRoot\app.manifest" `
    "/resource:$PSScriptRoot\commands.txt,commands.txt" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll "$PSScriptRoot\ZoneMenu.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
