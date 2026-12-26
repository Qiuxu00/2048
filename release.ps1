param([switch]$Built)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (!$Built) { & .\build.ps1 -Test -Quick }
if ((Get-FileHash -LiteralPath '2048.exe').Hash -ne (Get-Content -LiteralPath '2048.exe.sha256' -Raw).Trim()) {
    throw 'Game checksum mismatch. Run build.ps1 again.'
}
New-Item -Path release -ItemType Directory -Force | Out-Null
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $compiler)) { $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
& $compiler /nologo /codepage:65001 /optimize+ /target:winexe /win32icon:build\Heguang.ico /win32manifest:app.manifest /out:release\2048-Setup.exe /resource:2048.exe,2048.exe /resource:2048.exe.sha256,2048.exe.sha256 /resource:install.ps1,install.ps1 /resource:LICENSE,LICENSE tools\Setup.cs
if ($LASTEXITCODE) { throw 'Setup build failed' }
$setup = Start-Process -FilePath .\release\2048-Setup.exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($setup.ExitCode -ne 0) { throw "Installer test failed ($($setup.ExitCode))" }
$setup.Dispose()
$guide = '使用说明.md'
Compress-Archive -LiteralPath '2048.exe','2048.exe.sha256','install.ps1',$guide,'LICENSE' -DestinationPath release\2048-Windows.zip -Force
Compress-Archive -LiteralPath 'build\WinPreview.exe',$guide,'LICENSE' -DestinationPath release\2048-Preview.zip -Force
$source = @('.gitattributes','.gitignore','.github\workflows\windows.yml','app.manifest','build.ps1','install.ps1','release.ps1','README.md','LICENSE',$guide,'AI-results.csv','AI-验收报告.md','tests\Install.ps1')
$source += Get-ChildItem -Path 'src\*.cs','tools\*.cs','tests\*.cs' -File | ForEach-Object { $_.FullName.Substring($PSScriptRoot.Length+1) }
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
$archive = Join-Path $PSScriptRoot 'release\2048-Source.zip'
$stream = [IO.File]::Create($archive)
try {
    $zip = [IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $source) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $PSScriptRoot $item),$item.Replace('\','/'))
        }
    } finally { $zip.Dispose() }
} finally { $stream.Dispose() }
$check = Join-Path $PSScriptRoot ('build\package-'+[Guid]::NewGuid())
Expand-Archive -LiteralPath release\2048-Windows.zip -DestinationPath $check
& .\tests\Install.ps1 -Package $check
$assets = '2048-Setup.exe','2048-Windows.zip','2048-Preview.zip','2048-Source.zip'
$assets | ForEach-Object {
    $hash = (Get-FileHash -LiteralPath (Join-Path release $_)).Hash
    "$hash  $_"
} | Set-Content -LiteralPath release\SHA256SUMS.txt -Encoding ASCII
Get-Content -LiteralPath release\SHA256SUMS.txt
