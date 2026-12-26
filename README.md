# 2048

[下载安装器](https://github.com/Qiuxu00/2048/releases/latest/download/2048-Setup.exe) · [下载免安装版](https://github.com/Qiuxu00/2048/releases/latest/download/2048-Windows.zip)

一款在 Windows 10 / 11 上离线游玩的 4×4 数字合并游戏。每走一步，棋盘下方都会冒出新芽。合出 **2048** 时，花朵会一起绽放。你可以在这里停表，挑战更少的通关步数，也可以继续把两个 2048 合成 4096。

## 游玩视频

[下载高清 MP4](https://raw.githubusercontent.com/Qiuxu00/2048/main/media/gameplay.mp4) · 约 35 秒 · 中文字幕

[![游玩演示：经典模式合出 2048，花开后在无限模式继续挑战，最后展示实验室的隐藏块和自动重放](media/gameplay.gif)](https://raw.githubusercontent.com/Qiuxu00/2048/main/media/gameplay.mp4)

**00:00** 经典模式开局与通关　·　**00:15** 无限模式花开后继续　·　**00:25** 实验室三项挑战叠加

演示用游戏内置求解器生成经典和无限模式的走法。经典模式从开局跳到通关前九步，展示最后一次合并。

## 怎么玩

用 **方向键**、**WASD** 或在棋盘上**按住鼠标拖动**。所有方块会一起滑向选定方向，相同数字相遇时合并，每个方块每步最多合并一次。只要盘面发生变化且对局仍在继续，就会随机出现一个 2 或 4。撞墙不计步。

例如，`2 · 2 · 4 · 空` 向左滑时，两个 2 会先合成 4，和原来的 4 并排。再向左滑一次，才能合出 8。

### 开局前选择模式

| 模式 | 目标 | 排名规则 |
| --- | --- | --- |
| **Classic** 经典 | 合出 2048 即通关。第一次有效移动开始计时，中途不停表 | 通关综合分为 10,000 减去步数，同分时用时短的排在前面。未通关得 0 分 |
| **Infinity** 无限 | 合出 2048 后继续，直到无路可走 | 只按最大数字块排名，同值并列 |
| **INSANE LAB** 实验室 | 自由叠加下方挑战，玩到无路可走。无计时、AI、撤销和复盘 | 最大数字块 ×（1 + 难度分），独立保留前 15 名 |

点击右上角的 **CLASSIC** 可切换到 **INFINITY**，点击 **INSANE LAB** 可进入实验室。实验室的开关在第一步后锁定。

- **Mugen（+2）**　较大的初始块变成 ∞。它能移动、占格，不能合并，也不参与最大块统计。
- **Invisible I（+0.5）**　新块显示浅蓝色问号，下一次有效移动时揭晓。
- **Invisible II（+2）**　新块起初完全隐形，走一步才显示问号，再走两步揭晓。与已知块合并时立即揭晓。两个未知块合并时，取较长的剩余步数，合并这步也计入倒数。
- **Echo（+3）**　每走 20 个有效步骤，棋盘变灰，按原顺序自动重走最后三个方向。重放会改变当前盘面，撞墙也消耗一次重放。

### 练习与复盘

想试不同走法，可以在开局前打开 **UNDO**，用 `Ctrl+Z` 连续撤销。打开 **HINTS** 后，棋盘会向建议的移动方向倾斜。**AI ASSISTANT** 尽量让对局持续下去，**AI KILLER** 则尝试尽快走进死局。启用过任一辅助功能的对局不保存、不入榜。

**HISTORY** 保留最近 30 天的经典和无限模式正式记录。打开经典对局的 **REVIEW**，游戏才会在本机估算每一步的通关概率。点击曲线或 **DROPS** 中下降至少 15 个百分点的步骤，可以回看当时的盘面，对比你的选择和 AI 的建议。**AI MATCH** 显示整局走法与 AI 建议一致的比例。

## 安装与卸载

安装版会在桌面创建 **2048** 快捷方式。免安装版解压后双击 `2048.exe` 即可游玩。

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
