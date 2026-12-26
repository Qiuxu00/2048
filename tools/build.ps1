$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $compiler)) { $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
function Invoke-Compile {
    & $compiler /nologo /codepage:65001 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll @args
    if ($LASTEXITCODE) { throw "Compilation failed" }
}
New-Item -ItemType Directory -Force -Path build,release | Out-Null
Invoke-Compile /out:build\Icon.exe /main:CreateIcon tools\Icon.cs src\*.cs
& .\build\Icon.exe
if ($LASTEXITCODE) { throw "Icon creation failed" }
Invoke-Compile /target:winexe /out:2048.exe /win32icon:build\2048.ico /win32manifest:tools\app.manifest src\*.cs
(Get-FileHash -LiteralPath 2048.exe).Hash | Set-Content -Encoding ASCII build\2048.exe.sha256
Invoke-Compile /target:winexe /out:release\2048-Setup.exe /win32icon:build\2048.ico /win32manifest:tools\app.manifest '/resource:2048.exe,2048.exe' '/resource:build\2048.exe.sha256,2048.exe.sha256' '/resource:tools\install.ps1,install.ps1' '/resource:LICENSE,LICENSE' tools\Setup.cs
$setup = Start-Process -FilePath .\release\2048-Setup.exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
try {
    if ($setup.ExitCode -ne 0) { throw "Installer test failed ($($setup.ExitCode))" }
} finally { $setup.Dispose() }
Compress-Archive -LiteralPath '2048.exe','LICENSE' -DestinationPath release\2048-Windows.zip -Force
'2048-Setup.exe','2048-Windows.zip' | ForEach-Object {
    $hash = (Get-FileHash -LiteralPath (Join-Path release $_)).Hash
    "$hash  $_"
} | Set-Content -LiteralPath release\SHA256SUMS.txt -Encoding ASCII
Get-Content -LiteralPath release\SHA256SUMS.txt
