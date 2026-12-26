<p align="center">
  <img src="media/rift.svg" width="100%" alt="2048 · INSANE LAB · RIFT　最高难度 10.5　无撤销、无提示、无复盘">
</p>

<p align="center">
  <strong><a href="https://github.com/Qiuxu00/2048/releases/latest/download/2048-Setup.exe">下载 Windows 安装版</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/Qiuxu00/2048/releases/latest/download/2048-Windows.zip">免安装 ZIP</a>
  &nbsp; · &nbsp; <a href="#install">PowerShell 一键安装</a>
  &nbsp; · &nbsp; <a href="#video">游玩视频</a>
</p>

<p align="center"><sub>WINDOWS 10 / 11　　·　　4 × 4　　·　　完全离线　　·　　MIT</sub></p>

**在经典模式里，合出 2048，满屏的花会一起开。** 在 INSANE LAB 里，你得先想办法让两个 1024 活着碰面。

## 还剩 3 步。之后，棋盘接管。

你把最大的 `32` 留在红线左边，第三行最右侧刚好空出一格。倒数归零。刚才按过的 **→ ↑ ←**，棋盘会再走一遍。

**第一下，32 就变成了 16。** 你还得看它走完另外两步。

<p align="center">
  <img src="media/rift.gif" width="738" alt="四项挑战全开。倒数结束后 Echo 自动向右移动，第三行的 32 穿过裂隙变成 16，随后棋盘自动向上、向左移动。">
  <br>
  <sub>游戏实录 · 0.6 倍速 · 留意第三行，裂隙变灰后仍然生效</sub>
</p>

## INSANE LAB　/　10.5

第一步之前进入 **INSANE LAB**，打开 **MUGEN**、**ECHO**、**RIFT**，把 **INVISIBLE** 切到 **II**。走出第一步，开关锁定。没有 AI、撤销、提示、计时或复盘。

| 开关 | 难度 | 你要付出的代价 |
| :--- | ---: | :--- |
| **MUGEN** | +2 | 较大的初始块变成 **∞**。它会滑动，永远占一格，无法合并。 |
| **INVISIBLE I** | +0.5 | 新块只显示浅蓝色问号。下一次有效移动才揭晓。 |
| **INVISIBLE II** | +2 | 你以为的空格里可能已经有东西了。新块走一步才露出问号，再走两步才显示数字。 |
| **ECHO** | +3 | 每走 20 个有效步骤，棋盘变灰，按原顺序重走最后三个方向。每 0.5 秒一步，撞墙也消耗一次重放。 |
| **RIFT** | +3.5 | 穿过中央红线，数字立刻减半，最低为 **1**。问号块和隐形块也躲不过，只有 ∞ 能原样穿过。 |

**最高难度挑战**　四项全开，合出 **2048**，坚持到无路可走。即使最后只剩一堆小数字，这局也至少值 **23,552** 分。敢把目标换成 **4096** 吗？

<details>
<summary><strong>展开查看裂隙判定、隐藏块合并和排行榜规则</strong></summary>

### 隔着红线，两个 64 能合并吗？

下面只看棋盘中间一行。向右滑动，`┃` 是固定裂隙，`·` 是空格。图中省略了移动后随机生成的新块。

```text
   ·   64 ┃ 32   16    →    ·    · ┃ 64   16
   ·   64 ┃ 64   16    →    ·   64 ┃ 64   16
   ·    2 ┃  ·   16    →    ·    · ┃  1   16
```

第一行的 64 跨线减成 32，恰好能和对面的 32 合并。第二行的 64 如果跨线就只剩 32，无法和对面的 64 合并，所以它被挡在原地，数值不变。十字裂隙只覆盖中央四格之间的缝隙，走最外圈可以绕开它。

**Invisible II** 中，未知块与已知块合并时立即揭晓。两块未知块合并时，取两者剩余隐藏步数的较大值，合并这一步也计入倒数。I 和 II 只能选一个档位。

实验室一直玩到无路可走，提前退出或重开不入榜。合出 2048 后花会一直开着，即使大块后来被减半，结算仍是 **YOU WIN**。

**排名分 = 整局出现过的最大数字块 ×（1 + 难度分）**。∞ 不参与统计。独立榜单永久保留前 15 条，同分可重复占位。

</details>

## 从一颗新芽开始

用 **方向键**、**WASD** 或**鼠标拖动**让所有方块一起滑动。相同数字相遇时合并，每个方块每步最多合并一次。有效移动后，如果对局还在继续，会随机出现一个 2 或 4。撞墙不计步。

每走一步，棋盘下方都会冒出新芽。想看花开，先把两个 1024 拼在一起。

| 模式 | 什么时候结束 | 怎么排名 |
| --- | --- | --- |
| **CLASSIC** | 合出 2048 即通关。第一次有效移动开始计时，中途不停表 | 通关得 10,000 减去移动次数，同分用时短的优先。未通关得 0 分 |
| **INFINITY** | 合出 2048 后花开，偶尔有小鸟飞来。可以继续玩到无路可走 | 只按最大数字块排名，同值并列 |
| **INSANE LAB** | 24 种开关组合，全部玩到无路可走 | 按整局最高块和难度分排名，独立保留前 15 名 |

开局前点击右上角的 **CLASSIC** 切换到 **INFINITY**，或点击 **INSANE LAB** 进入实验室。

<a id="video"></a>
### 游玩视频

[![经典模式通关、无限模式开花和实验室重放演示](media/gameplay.gif)](https://raw.githubusercontent.com/Qiuxu00/2048/main/media/gameplay.mp4)

[下载高清 MP4](https://raw.githubusercontent.com/Qiuxu00/2048/main/media/gameplay.mp4)　·　约 35 秒　·　中文字幕

**00:00** 经典模式通关　　**00:15** 无限模式花开后继续　　**00:25** 实验室三项挑战叠加（未开启 RIFT）

经典和无限模式的演示使用内置求解器。经典模式从开局跳到通关前九步。

<details>
<summary><strong>练习、AI 代打与赛后复盘</strong></summary>

想试不同走法，可以在开局前打开 **UNDO**，用 `Ctrl+Z` 连续撤销。打开 **HINTS** 后，棋盘会向建议的移动方向倾斜。**AI ASSISTANT** 尽量让对局持续下去，**AI KILLER** 则尝试尽快走进死局。启用过任一辅助功能的对局不保存、不入榜。

**HISTORY** 保留最近 30 天的经典和无限模式正式记录。打开经典对局的 **REVIEW**，游戏才会在本机估算每一步的通关概率。点击曲线或 **DROPS** 中下降至少 15 个百分点的步骤，可以回看当时的盘面，对比你的选择和 AI 的建议。**AI MATCH** 显示整局走法与 AI 建议一致的比例。

</details>

<a id="install"></a>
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
