param([string]$OutputDir = (Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) { throw 'The 64-bit .NET Framework compiler is required.' }
$folder = New-Item -Path $OutputDir -ItemType Directory -Force
$target = Join-Path $folder.FullName 'TailscaleRepair.exe'
Push-Location -LiteralPath $PSScriptRoot
try {
    $base = @('/nologo','/platform:x64','/optimize+','/warnaserror+','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Runtime.Serialization.dll','/r:System.Management.dll')
    & $csc @base '/target:winexe' '/win32manifest:Repair.manifest' '/win32icon:Repair.ico' '/resource:LICENSE,LICENSE' "/out:$target" Engine.cs WindowsHost.cs App.cs Confirmation.cs UiLanguage.cs UiStrings.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compile failed.' }
    Get-FileHash -LiteralPath $target -Algorithm SHA256
} finally { Pop-Location }
