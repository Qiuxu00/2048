param([string]$Package = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..'
$test = Join-Path $root ('build\' + [Guid]::NewGuid())
$desktop = [IO.Directory]::CreateDirectory((Join-Path $test 'Desktop')).FullName
$dest = Join-Path $test 'Program'
$installer = Join-Path $Package 'install.ps1'
$source = Join-Path $Package '2048.exe'
$target = Join-Path $dest '2048.exe'
$shortcut = Join-Path $desktop 'Heguang 2048.lnk'
$argsInstall = @{Directory=$dest; Desktop=$desktop; LocalFile=$source}
$receipt = Join-Path $dest 'uninstall.ps1'
$bad = Join-Path $test 'corrupt.exe'
Set-Content -LiteralPath $bad -Value 'invalid'
Copy-Item -LiteralPath "$source.sha256" -Destination "$bad.sha256"
$failed = $false
try { & $installer -Directory $dest -Desktop $desktop -LocalFile $bad } catch { $failed = $true }
if (!$failed -or (Test-Path $target) -or (Test-Path $shortcut)) { throw 'corrupt payload accepted' }
Set-Content -LiteralPath $target -Value 'foreign'
foreach ($remove in @($false,$true)) {
    $failed = $false
    try { & $installer @argsInstall -Uninstall:$remove } catch { $failed = $true }
    if (!$failed -or (Get-Content $target) -ne 'foreign') { throw 'foreign executable touched' }
}
Remove-Item -LiteralPath $target
& $installer @argsInstall
if (!(Test-Path $shortcut) -or !(Test-Path $receipt)) { throw 'incomplete install' }
& $installer @argsInstall
$before = (Get-FileHash $target).Hash
$update = Join-Path $test 'update.exe'
Copy-Item -LiteralPath $source -Destination $update
Add-Content -LiteralPath $update -Value 'update fixture'
Set-Content -LiteralPath "$update.sha256" -Value (Get-FileHash $update).Hash
$lock = [IO.File]::OpenRead($shortcut)
try {
    $failed = $false
    try { & $installer -Directory $dest -Desktop $desktop -LocalFile $update } catch { $failed = $true }
    if (!$failed -or (Get-FileHash $target).Hash -ne $before) { throw 'rollback' }
} finally { $lock.Dispose() }
& $installer -Directory $dest -Desktop $desktop -LocalFile $update
& $installer @argsInstall
if ((Get-FileHash $target).Hash -ne (Get-FileHash $source).Hash) { throw 'upgrade' }
$history = Join-Path $dest 'history.csv'
Set-Content $history 'keep'
& $receipt -Desktop $desktop
if ((Test-Path $target) -or (Test-Path $shortcut) -or (Test-Path $receipt) -or (Get-Content $history) -ne 'keep') { throw 'uninstall' }
Remove-Item -LiteralPath $history
& $installer @argsInstall
& $installer @argsInstall -Uninstall
if (Test-Path -LiteralPath $dest) { throw 'leftover installation files' }
'PASS integrity, ownership, install, rollback, upgrade, standalone uninstall and history preservation'
