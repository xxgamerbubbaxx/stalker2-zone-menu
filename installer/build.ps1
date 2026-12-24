# Rebuilds ZoneMenu.zip and ZoneMenuInstaller.exe using the C# compiler included with Windows.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
Compress-Archive -Path "$root\ZoneMenu" -DestinationPath "$root\ZoneMenu.zip" -Force
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize `
    "/out:$root\ZoneMenuInstaller.exe" "/win32manifest:$PSScriptRoot\app.manifest" `
    "/resource:$root\ZoneMenu.zip,ZoneMenu.zip" `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll `
    "$PSScriptRoot\Installer.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
