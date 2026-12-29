$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
    $name = [string]([char]0x95ed) + [char]0x5634 + [char]0x5427
    $sources = @(Get-ChildItem -Path 'src/*.cs' | ForEach-Object { $_.FullName })
    & $compiler /nologo /target:winexe /codepage:65001 /platform:x64 /optimize+ "/out:$name/$name.exe" /win32icon:src/app.ico "/reference:$name/AForge.dll,$name/AForge.Video.dll,$name/AForge.Video.DirectShow.dll" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
} finally {
    Pop-Location
}
