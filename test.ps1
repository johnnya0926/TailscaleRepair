$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$folder = New-Item -Path (Join-Path $PSScriptRoot 'bin') -ItemType Directory -Force
Push-Location -LiteralPath $PSScriptRoot
try {
    $base = @('/nologo','/platform:x64','/codepage:65001','/warnaserror+','/r:System.Windows.Forms.dll','/r:System.Management.dll','/r:System.Runtime.Serialization.dll')
    foreach ($name in 'EngineTests','WindowsTests') {
        $target = Join-Path $folder.FullName ($name + '.exe')
        & $csc @base "/out:$target" Engine.cs WindowsHost.cs "$name.cs"
        if ($LASTEXITCODE -ne 0) { throw "Could not compile $name" }
        & $target
        if ($LASTEXITCODE -ne 0) { throw "$name failed" }
    }
} finally { Pop-Location }
