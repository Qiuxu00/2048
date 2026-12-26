param(
    [switch]$Uninstall,
    [string]$LocalFile = (Join-Path $PSScriptRoot '2048.exe'),
    [string]$Directory = (Join-Path $env:LOCALAPPDATA 'Programs\2048'),
    [string]$Desktop = [Environment]::GetFolderPath('DesktopDirectory')
)
$ErrorActionPreference = 'Stop'
if ((Split-Path -Leaf $PSCommandPath) -eq 'uninstall.ps1') {
    $Uninstall = $true
    $Directory = $PSScriptRoot
}
$Directory = [IO.Path]::GetFullPath($Directory)
$exe = Join-Path $Directory '2048.exe'
$receipt = Join-Path $Directory 'uninstall.ps1'
$legacy = Join-Path $env:LOCALAPPDATA 'Programs\Heguang2048'
$link = Join-Path $Desktop '2048.lnk'
if ($Directory -eq $legacy) { $link = Join-Path $Desktop 'Heguang 2048.lnk' }
$shell = New-Object -ComObject WScript.Shell
$hasLink = Test-Path -LiteralPath $link
$upgrade = Test-Path -LiteralPath $exe
$managed = Test-Path -LiteralPath $receipt
if ($hasLink -and $shell.CreateShortcut($link).TargetPath -ne $exe) {
    if (!$Uninstall) { throw 'Desktop shortcut belongs to another program.' }
    $hasLink = $false
}
if ($managed) {
    $header = Get-Content -LiteralPath $receipt -TotalCount 1
    if ($header -notmatch '^# (?:Heguang)?2048 ([0-9A-F]{64})$') { throw 'Unrecognized uninstall.ps1. No changes made.' }
    $installedHash = $Matches[1]
    if ($upgrade -and (Get-FileHash -LiteralPath $exe).Hash -ne $installedHash) {
        throw 'Installed executable was replaced. No changes made.'
    }
} elseif ($upgrade) {
    # Legacy installs have only a shortcut and the game.
    if (!$hasLink -or [Reflection.AssemblyName]::GetAssemblyName($exe).Name -ne '2048' -or
        $Directory -ne $legacy -or ![Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($exe)).GetType('Heguang.Game')) {
        throw 'Existing 2048.exe is not a recognized install.'
    }
}
if ($upgrade) {
    $lock = [IO.File]::Open($exe,'Open','ReadWrite','None')
    $lock.Dispose()
}
if ($Uninstall) {
    if (!$managed -and !$upgrade) { return }
    if ($upgrade) { Remove-Item -LiteralPath $exe }
    if ($hasLink) { Remove-Item -LiteralPath $link }
    if ($managed) { Remove-Item -LiteralPath $receipt }
    if ([IO.Directory]::GetFileSystemEntries($Directory).Length -eq 0) { [IO.Directory]::Delete($Directory) }
    Write-Output 'Uninstalled. Game history was kept.'
    return
}
$migrate = $false
if (!$PSBoundParameters.ContainsKey('Directory') -and (Test-Path -LiteralPath "$legacy\uninstall.ps1") -and
    (Test-Path -LiteralPath "$legacy\2048.exe")) {
    $old = Get-Content -LiteralPath "$legacy\uninstall.ps1" -TotalCount 1
    if ($old -match '^# Heguang2048 ([0-9A-F]{64})$' -and (Get-FileHash -LiteralPath "$legacy\2048.exe").Hash -eq $Matches[1]) {
        $lock = [IO.File]::Open("$legacy\2048.exe",'Open','ReadWrite','None')
        $lock.Dispose()
        $migrate = $true
    }
}
$expected = (Get-Content -Raw -LiteralPath "$LocalFile.sha256").Trim()
if ($expected -notmatch '^[0-9a-f]{64}$') { throw 'Invalid SHA256' }
[void][IO.Directory]::CreateDirectory($Directory)
$id = [Guid]::NewGuid().ToString()
$stage = @( (Join-Path $Directory "$id.tmp"), (Join-Path $Directory "$id.ps1"), (Join-Path $Desktop "$id.lnk") )
$targets = @($exe,$receipt,$link)
$replacing = @($upgrade,$managed,$hasLink)
$done = 0
try {
    Copy-Item -LiteralPath $LocalFile -Destination $stage[0]
    if ((Get-FileHash -LiteralPath $stage[0]).Hash -ne $expected) { throw 'SHA256 mismatch' }
    $body = [IO.File]::ReadAllText($PSCommandPath)
    $license = Join-Path $PSScriptRoot 'LICENSE'
    if (Test-Path -LiteralPath $license) {
        $body += [Environment]::NewLine + (([IO.File]::ReadAllLines($license) | ForEach-Object { '# ' + $_ }) -join [Environment]::NewLine)
    }
    [IO.File]::WriteAllText($stage[1], "# 2048 $expected" + [Environment]::NewLine + $body)
    $shortcut = $shell.CreateShortcut($stage[2])
    $shortcut.TargetPath = $exe
    $shortcut.WorkingDirectory = $Directory
    $shortcut.Save()
    try {
        for ($i=0; $i -lt $targets.Length; $i++) {
            if ($replacing[$i]) { [IO.File]::Replace($stage[$i],$targets[$i],($stage[$i]+'.bak')) }
            else { [IO.File]::Move($stage[$i],$targets[$i]) }
            $done++
        }
    } catch {
        for ($i=$done-1; $i -ge 0; $i--) {
            if ($replacing[$i]) { [IO.File]::Replace(($stage[$i]+'.bak'),$targets[$i],[NullString]::Value) }
            else { Remove-Item -LiteralPath $targets[$i] }
        }
        throw
    }
    foreach ($path in $stage) {
        if (Test-Path -LiteralPath ($path+'.bak')) { Remove-Item -LiteralPath ($path+'.bak') }
    }
    if ($migrate) { & $PSCommandPath -Uninstall -Directory $legacy -Desktop $Desktop }
    Write-Output "Installed $link"
} finally {
    foreach ($path in $stage) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
}
