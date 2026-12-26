param([switch]$Test,[switch]$Quick)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (!(Test-Path $compiler)) { $compiler = "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
function Invoke-Compile {
    & $compiler /nologo /codepage:65001 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll @args
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed" }
}
New-Item -ItemType Directory -Force -Path build | Out-Null
Invoke-Compile /out:build\Icon.exe /main:CreateIcon tools\Icon.cs src\*.cs
& .\build\Icon.exe
if ($LASTEXITCODE -ne 0) { throw "Icon creation failed" }
Invoke-Compile /target:winexe /out:2048.exe /win32icon:build\Heguang.ico /win32manifest:app.manifest src\*.cs
(Get-FileHash -LiteralPath .\2048.exe -Algorithm SHA256).Hash | Set-Content -Encoding ASCII .\2048.exe.sha256
if ($Test) {
    Invoke-Compile /out:build\LabChecks.exe /main:Heguang.Window src\*.cs tests\Core.cs tests\LabChecks.cs
    & .\build\LabChecks.exe | Tee-Object -FilePath build\lab-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Lab tests failed" }
    Invoke-Compile /out:build\EchoTiming.exe /main:Heguang.EchoTiming src\*.cs tests\Core.cs tests\LabChecks.cs tests\EchoTiming.cs
    & .\build\EchoTiming.exe | Tee-Object -FilePath build\echo-timing.txt
    if ($LASTEXITCODE -ne 0) { throw "Echo timing failed" }
    Invoke-Compile /out:build\SearchChecks.exe /main:Heguang.Solver src\*.cs tests\SearchChecks.cs
    & .\build\SearchChecks.exe | Tee-Object -FilePath build\search-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Search tests failed" }
    Invoke-Compile /out:build\Infinity.exe /main:Heguang.Window src\*.cs tests\Core.cs tests\Infinity.cs
    $options = @()
    if ($Quick) { $options = @('--timing') }
    & .\build\Infinity.exe @options | Tee-Object -FilePath build\infinity-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Infinity test failed" }
    Invoke-Compile /out:build\Core.exe /reference:2048.exe tests\Core.cs
    Copy-Item -LiteralPath .\2048.exe -Destination .\build\2048.exe -Force
    & .\build\Core.exe | Tee-Object -FilePath build\core-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Core test failed" }
    Invoke-Compile /out:build\Views.exe /reference:2048.exe /main:Views tests\Core.cs tests\Views.cs
    & .\build\Views.exe | Tee-Object -FilePath build\ui-results.txt
    if ($LASTEXITCODE -ne 0) { throw "View test failed" }
    Invoke-Compile /out:build\GardenViews.exe /reference:2048.exe /main:GardenViews tests\Core.cs tests\GardenViews.cs
    & .\build\GardenViews.exe | Tee-Object -FilePath build\garden-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Garden test failed" }
    Invoke-Compile /out:build\CompareAI.exe /reference:2048.exe tests\CompareAI.cs
    Invoke-Compile /out:build\RunGame.exe /reference:2048.exe tests\RunGame.cs
    Invoke-Compile /out:build\FrameTimes.exe /main:Heguang.Window src\*.cs tests\Core.cs tests\FrameTimes.cs
    Invoke-Compile /out:build\FrameLoop.exe /reference:2048.exe /main:FrameLoop /win32manifest:app.manifest tests\Core.cs tests\FrameLoop.cs
    Invoke-Compile /target:winexe /out:build\WinPreview.exe /main:Heguang.Window /win32icon:build\Heguang.ico /win32manifest:app.manifest src\*.cs tests\Core.cs tests\WinPreview.cs
    Invoke-Compile /out:build\Resources.exe /main:Heguang.Window src\*.cs tests\Core.cs tests\Resources.cs
    & .\build\Resources.exe | Tee-Object -FilePath build\resource-results.txt
    if ($LASTEXITCODE -ne 0) { throw "Resource tests failed" }
}
