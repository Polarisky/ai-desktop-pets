<div align="center">

# AI Desktop Pets — 紫猫 · 白龙 · 小螃蟹 · 蓝鲸 Windows 像素桌面宠物

**简体中文** | [English](README_EN.md)

[![Release](https://img.shields.io/github/v/release/Polarisky/ai-desktop-pets?color=9e8ee8&label=Release)](https://github.com/Polarisky/ai-desktop-pets/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-5eead4.svg)](LICENSE)
[![Platform](https://img.shields.io/badge/Windows-10%20%2F%2011-7eb6ff.svg)](#快速开始)

一款超轻量级、纯原生、零外部依赖的 **Windows 10/11 像素桌面宠物**（C# / WPF `SoftwareOnly`，编译后仅约 `225 KB`，零逐帧内存泄漏）。  
实时监听 **Google Antigravity**、**OpenAI Codex**、**Claude Code** 与 **DeepSeekHarness (`dsh`)** 四大 AI 编程助手——**启动 1 个 AI 就干净显示 1 只宠，启动多个自动同台显示多只（最多四宠同台并肩作战）！**

<table>
  <tr>
    <td align="center"><img src="docs/demo-battle.gif" alt="All-4 Pets Bug Battle" /><br/><sub>🌟 四宠同台武装御敌作战（紫猫 + 白龙 + 小螃蟹 + 蓝鲸）</sub></td>
    <td align="center"><img src="docs/demo-crab-dance.gif" alt="Claude Crab & DeepSeek Whale Dance" /><br/><sub>🦀 Claude 小螃蟹 &amp; 🐋 DeepSeek 蓝鲸 · 听歌热舞 + 喂草莓</sub></td>
  </tr>
</table>

![AI Desktop Pets Preview](docs/preview.png)

</div>

---

## 核心特性

### 1. 🐾 四大像素主角 & 「随用随现」1~4 宠动态舞台（v2.5 支持单 AI 精准单宠！）
- **🐱 Antigravity 紫猫** · **🐉 Codex 白龙** · **🦀 Claude 小螃蟹** · **🐋 DeepSeek 蓝鲸**（工作/开心时头顶还会喷出像素小水花 💦）；
- **✨ 随用随现动态阵容（默认）**：自动检测电脑上正在运行四大 AI 中的哪几个——**只启动 1 个（例如仅 Codex 或仅 Antigravity）就清爽只显示 1 只对应宠物，启动 2 / 3 / 4 个自动平滑加宽舞台同台显示 2 / 3 / 4 只**，零重叠；也可在 **⚙️ 偏好设置** 中一键锁定 **🌟 四宠常驻同台**、经典双宠或开启 **🤝 单助手伴跑组队**；
- **双通道高可靠监听**：官方 Hooks（毫秒级推送）+ 本地日志被动监听（支持 Antigravity `transcript.jsonl`、Codex `rollout-*.jsonl`、Claude `~/.claude/projects/**/*.jsonl`、DeepSeekHarness `~/.dsh/**/*.jsonl` 与 `.jsonl.zst` 实时流增长检测）；
- **开放扩展架构**：内置 `AgentRegistry` 与通用本地 Hook/UDP 协议（详见 [docs/HOOK_PROTOCOL.md](docs/HOOK_PROTOCOL.md) 与 [CONTRIBUTING.md](CONTRIBUTING.md)），为社区预留了 **Zcode、CodeBuddy、WorkBuddy、豆包、Qoder、Cursor、Gemini CLI** 等更多 AI 角色的零门槛扩展位！

### 2. ⚔️ 多 Agent 协同作战剧场（6 套像素大戏）
当 2~4 位 AI 助手同时工作时（或在 **⚙️ 偏好设置** 中勾选 **🤝 单助手伴跑组队** 时），桌面宠物们会轮播 6 套协同演出：
- **⚔️ 代码世界御敌作战**：穿戴像素骑士头盔与护盾、手握光剑/烈焰剑/珊瑚刃，联手击退绿色 Bug 甲虫、红眼 404 幽灵和紫色内存泄漏史莱姆，爆出 `FIX!` / `PASS` / `-99`；
- **🏗️ 联手像素建造工坊**：戴黄色安全帽一起焊接像素小火箭，完工触发 `DEPLOY!` 点火升空；
- **🔮 黑曜魔法阵炼金召唤** · **🏓 极限 Token 乒乓接力** · **💻 双核并排爆肝** · **🌈 萌系叠叠乐（彩虹极光披风）**。

### 3. 🎵 网易云音乐 / 汽水音乐 / QQ 音乐原生联动
- 基于 Windows 原生 `SMTC` 接口，**开箱自动识别网易云音乐、汽水音乐与 QQ 音乐**（也支持一键勾选兼容浏览器 / Spotify 等）；
- **自动匹配氛围配色**：网易云樱绯红、汽水薄荷绿、QQ 翡翠绿；关闭播放器后自动隐藏；
- **可折叠像素音符方块**：点右侧 **`–`** 缩成角落 `24×24` 像素音符块，悬停偷看歌名，点击展开；
- **放歌热舞动画**：音乐播放时宠物跟着节拍摇摆迈步、飘出彩色像素音符 `♪ ♫`！

### 4. 🎀 宠物小衣橱、🍓 投喂零食、⚙️ 偏好设置 & 🌐 中英双语
- **🎀 宠物小衣橱**：樱花粉蝴蝶结 / 头顶嫩芽小花 / 迷你小皇冠 / 萌宠耳麦随时换装；
- **🎨 氛围光环配色**：经典 **`✨ 黑曜紫金`** 与温柔治愈 **`🌸 樱花马卡龙`**；
- **🍓 投喂小零食**：投喂甜草莓 / 珍珠奶茶 / 小鱼干，看两只小可爱跑过来一口口啃完冒爱心；
- **⚙️ 按需弹出偏好设置窗口 & 🌐 中英双语切换**：关闭窗口即彻底释放内存（0 MB 常驻开销），支持跟随系统自动切换中文/英文；
- **✨ 丰富手势**：左键直接拖动到桌面任意角落或副屏（靠边自动微磁吸）、单击跳跃、双击专属小技能、头顶左右晃鼠标「摸头」冒爱心。

### 5. 🐧 QQ & 💬 微信前台停留彩蛋（100% 隐私安全）
- 仅检测当前前台窗口进程名（`QQ` / `TIM`、`Weixin` / `WeChat`），**绝不读取任何窗口标题或聊天内容**（详见 [SECURITY.md](SECURITY.md)）；
- 连续停留默认 15 秒（可调或关闭），召唤红围巾 **QQ 像素小企鹅** 或 **微信翠绿双气泡精灵** 上台互动。

### 6. 💚 稳健、省电、迷你番茄钟与健康体检
- **纯原生零依赖**：C# / WPF `SoftwareOnly`，全冻结缓存画刷与字体，零逐帧几何/句柄泄漏；
- **全屏自动隐藏省电**：全屏游戏、电影或 PPT 时自动隐藏并将占用降至近 `0%` CPU；
- **🍅 可选迷你番茄钟 & 💧 喝水护眼提醒**：支持 25/30/45/60 分钟温柔气泡提醒与右上角迷你番茄倒计时角标；
- **🩺 崩溃兜底 + 一键诊断报告 + 手动检查更新**：异常自动记录到 `%LocalAppData%\AiDesktopPets\crash.log`，在战报面板可一键复制脱敏诊断报告用于提 Issue，或手动点击检查 GitHub 新版本（默认绝不后台联网）。

---

## 快速开始

### 方式一：直接下载便携包（推荐）
前往右侧 **[Releases](https://github.com/Polarisky/ai-desktop-pets/releases)** 页面下载 `AI-Desktop-Pets-vX.X.X-Portable.zip`，解压到固定目录后直接双击 **`启动桌宠.bat`** 即可！  
*(可选双击 `开启增强监听(可选).bat` 接入 Antigravity / Codex / Claude Code 官方 Hooks，实现毫秒级响应与审批蹦跳提醒。)*

> **提示（Windows 11 首次运行）**：由于开源项目当前尚未购买商业代码签名证书，若弹出 SmartScreen 蓝框，点击 **「更多信息 → 仍要运行」** 即可；若电脑开启了 Windows 11「智能应用控制」，可查看 [SECURITY.md](SECURITY.md) 或采用方式二直接从本仓库源码本地一键编译。

### 方式二：从源码一键本地编译（零 SDK 依赖）
任何 Windows 10 / 11 电脑均自带 `.NET Framework` 编译器，克隆仓库后直接运行：

```powershell
# 编译 AiDesktopPets.exe 与 pet-hook.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# （可选）自动检测并安装 Antigravity / Codex / Claude Code 生命周期 Hooks（自动备份原配置）
powershell -ExecutionPolicy Bypass -File .\install-hooks.ps1

# 启动桌宠
.\start-pets.bat

# （可选）打包成可分享的绿色便携 ZIP
powershell -ExecutionPolicy Bypass -File .\package.ps1
```

---

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Committers and reviewers**: [@Polarisky](https://github.com/Polarisky)
- **Approvers**: [@Polarisky](https://github.com/Polarisky)
- **Privacy Policy**: This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it. See [SECURITY.md](SECURITY.md) for full security and privacy details.

---

## 更多文档与社区

- [更新日志 (CHANGELOG.md)](CHANGELOG.md)
- [开放通用 Hook / UDP 接入协议 (docs/HOOK_PROTOCOL.md)](docs/HOOK_PROTOCOL.md)
- [参与贡献与自定义像素画指南 (CONTRIBUTING.md)](CONTRIBUTING.md)
- [安全、隐私与代码签名政策 (SECURITY.md)](SECURITY.md)
- **开源协议**：采用 [MIT License](LICENSE)，所有代码与像素点阵动画均为独立原创编写。
