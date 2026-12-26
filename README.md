# 合光 2048

Windows 10 / 11 上的离线 4×4 方块游戏。支持方向键、WASD 和鼠标拖动。游戏使用 C#、WinForms 和 GDI+，需要 .NET Framework 4.5 或更高版本，无需 Python、模型文件或在线服务。

- **Classic** 合出 2048 即通关。首步有效移动开始计时，赛后可查看胜率曲线和关键选择。
- **Infinity** 达到 2048 后继续游戏，按最大块排名。可以手动操作，也能让 AI 接管。
- **INSANE LAB** 自由组合 Mugen、Invisible 和 Echo，保留独立的前 15 名。

详见[玩法和计分规则](./使用说明.md)。使用撤销、提示或 AI 代打的对局不入榜。

## 下载和安装

发布后可从 [GitHub Releases](https://github.com/Qiuxu00/2048/releases/latest) 选择以下文件。首次发布前请使用本地 `release` 目录中的文件。

| 文件 | 用途 |
| --- | --- |
| `2048-Setup.exe` | 双击安装或更新，自动创建桌面快捷方式 |
| `2048-Windows.zip` | 解压后双击 `2048.exe` 直接玩，也可以运行随包安装脚本 |
| `2048-Preview.zip` | 隔离存档的动画和玩法预览 |
| `2048-Source.zip` | 包含构建脚本、测试和 MIT 许可证的源码 |
| `SHA256SUMS.txt` | 各发布文件的 SHA-256 校验值 |

安装只影响当前用户。默认目录是 `%LOCALAPPDATA%\Programs\Heguang2048`。升级或卸载前请关闭游戏。程序未签名，请确认下载来源。校验文件和程序来自同一发布页，可用于发现下载损坏。

### PowerShell 一行安装

本地安装时在项目根目录运行，或在下载目录中将路径改为 `.\2048-Setup.exe`。

```powershell
Start-Process -FilePath .\release\2048-Setup.exe -Wait
```

**首次发布后**，Windows PowerShell 5.1 可直接运行下面一行。命令从 Qiuxu00/2048 下载最新安装器，校验 SHA-256 后打开安装确认窗口，结束后清理临时文件。

```powershell
& { $ErrorActionPreference='Stop'; $u='https://github.com/Qiuxu00/2048/releases/latest/download'; $p=Join-Path $env:TEMP ("2048-"+[guid]::NewGuid()+".exe"); try { $s=(Invoke-RestMethod "$u/SHA256SUMS.txt") -split '\r?\n' -match '^[0-9a-f]{64}  2048-Setup\.exe$'; Invoke-WebRequest "$u/2048-Setup.exe" -UseBasicParsing -OutFile $p; if (!$s -or (Get-FileHash $p).Hash -ne ($s -split ' ')[0]) { throw 'SHA256 mismatch' }; if ((Start-Process $p -Wait -PassThru).ExitCode) { throw 'Install failed' } } finally { if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p } } }
```

### PowerShell 卸载

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$env:LOCALAPPDATA\Programs\Heguang2048\uninstall.ps1"
```

卸载保留 `%LOCALAPPDATA%\Heguang2048` 中的本地成绩和复盘。便携版没有安装步骤，关闭游戏后移除解压目录中的游戏文件即可。

## 构建和测试

在 Windows PowerShell 5.1 中从仓库根目录执行。编译器来自 .NET Framework，构建和游戏均可离线运行。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Test -Quick
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\release.ps1
```

第一条生成单文件程序和校验值。第二条检查游戏逻辑、搜索、渲染、Echo 时序、窗口资源和退出清理。去掉 `-Quick` 可额外测试 500 步撤销及完整的 Infinity 模拟。

第三条会重新构建、执行快速测试、在临时目录自检安装器、验证 ZIP 安装和卸载，再将发布文件写入 `release`。已完成构建及测试时可加 `-Built` 复用本地构建。GitHub Actions 只生成构建产物，发布时将表中的五个文件附加到同一份 GitHub Release，并标为最新稳定版。

## 离线求解

`src/Solver.cs` 负责 Expectimax、时间预算和缓存，`src/Heuristic.cs` 负责行列估值和末层出块期望，`src/Forecast.cs` 仅在打开复盘时估算通关概率。算法参考 [nneonneo/2048-ai 的搜索与行评分实现](https://github.com/nneonneo/2048-ai/blob/master/2048.cpp)，使用 C# 在本机计算，无需模型文件或网络。

`build.ps1 -Test` 同时运行 `tests/SearchChecks.cs` 的穷举对照，生成 `build\CompareAI.exe`。执行 `.\build\CompareAI.exe 8 9` 可从种子 9 开始连续测试 8 局 Infinity，直到死局。程序统计每局合并得分及最大方块，独立于正式榜单，不写入历史。旧版对照需把同一份 `tests/CompareAI.cs` 编译到旧版 2048.exe 旁，并在编译时引用该文件。不同版本请使用独立目录。

## 致谢与许可

界面设计参考 [RhineLabUI](https://github.com/LBEILC/RhineLabUI)，图标和数字轮廓随源码提供。AI 的设计和历史测试数据见[算法报告](./AI-验收报告.md)。本项目按 [MIT 许可证](./LICENSE) 分发。
