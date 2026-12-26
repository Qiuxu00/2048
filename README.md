# 2048

[下载安装器](https://github.com/Qiuxu00/2048/releases/latest/download/2048-Setup.exe) · [下载免安装版](https://github.com/Qiuxu00/2048/releases/latest/download/2048-Windows.zip)

Windows 10 / 11 离线单机游戏。安装版会在桌面创建 **2048** 快捷方式。免安装版解压后双击 `2048.exe` 即可游玩。

用方向键、WASD 或鼠标拖动滑块。开局前可切换模式。

- **Classic** 合出 2048 即通关，支持计时、排名和赛后复盘。
- **Infinity** 合出 2048 后继续，按最大方块排名。
- **INSANE LAB** 自由组合 Mugen、Invisible 和 Echo，独立排名。

启用过撤销、提示或 AI 代打的对局不入榜。

### PowerShell 安装

```powershell
& { $ErrorActionPreference='Stop'; $u='https://github.com/Qiuxu00/2048/releases/latest/download'; $p=Join-Path $env:TEMP ("2048-"+[guid]::NewGuid()+".exe"); try { $s=(Invoke-RestMethod "$u/SHA256SUMS.txt") -split '\r?\n' -match '^[0-9a-f]{64}  2048-Setup\.exe$'; Invoke-WebRequest "$u/2048-Setup.exe" -UseBasicParsing -OutFile $p; if (!$s -or (Get-FileHash $p).Hash -ne ($s -split ' ')[0]) { throw 'SHA256 mismatch' }; if ((Start-Process $p -Wait -PassThru).ExitCode) { throw 'Install failed' } } finally { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p } } }
```

### PowerShell 卸载

先关闭游戏。卸载保留本地记录。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\Programs\2048\uninstall.ps1"
```

从源码构建可运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\tools\build.ps1`。安装器未签名。项目采用 [MIT 许可证](LICENSE)。
