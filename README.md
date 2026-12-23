# AI Desktop Pets — 紫猫 & 白龙 Windows 像素桌面宠物

一款超轻量级、纯原生、零外部依赖的 **Windows 10/11 像素桌面宠物**（C# / WPF `SoftwareOnly`，编译后仅约 `167 KB`，零逐帧内存泄漏）。  
实时监听 **Google Antigravity** 与 **OpenAI Codex** 的工作状态，支持 **6 套双宠协同作战剧场**、**网易云 / 汽水 / QQ 音乐原生切歌与放歌跳舞**、**宠物小衣橱与零食投喂**，以及 **QQ / 微信前台停留彩蛋互动**。

> Lightweight, zero-dependency, 100% offline Windows pixel desktop companions (**Purple Cat** for Antigravity & **White Dragon** for Codex) featuring 6 co-op work scenes, native SMTC music controls & dancing, wardrobe accessories, snack feeding, and privacy-safe companion interactions.

![AI Desktop Pets Preview](docs/preview.png)

---

## 核心特性

### 1. ⚔️ 双 Agent 协同作战剧场（6 套像素大戏）
当 **Antigravity 紫猫** 与 **Codex 白龙** 同时工作时（或只安装了单个工具如 **仅 Codex** 时，通过内置的 **🤝 单助手伴跑组队模式** 自动触发），两只宠物会按序轮播 6 套协同演出（右键菜单可自由勾选或随时点播）：
- **⚔️ 代码世界御敌作战**：穿戴像素骑士头盔与护盾、手握星辰光剑与烈焰巨剑，联手击退绿色 Bug 甲虫、红眼 404 幽灵和紫色内存泄漏史莱姆，爆出像素碎片与 `FIX!` / `PASS` / `-99`！
- **🏗️ 联手像素建造工坊**：戴黄色安全帽一起焊接搭出像素代码小火箭，完工触发 `DEPLOY!` 点火发射升空。
- **🔮 黑曜魔法阵炼金召唤**：戴尖顶巫师帽围绕旋转紫金魔法阵吟唱，凝聚悬浮发光的棱镜水晶。
- **🏓 极限 Token 乒乓接力**：高速互打拖着紫金彗星尾迹的 Token 能量球。
- **💻 双核并排爆肝** & **🌈 萌系叠叠乐（彩虹极光披风）**。

### 2. 🎵 网易云音乐 / 汽水音乐 / QQ 音乐原生联动
- 基于 Windows 原生 `SMTC` 接口，**开箱自动识别网易云音乐、汽水音乐与 QQ 音乐**（无需额外配置，也支持一键勾选兼容浏览器/Spotify 等）；
- **自动匹配氛围配色**：网易云温柔樱绯红、汽水薄荷绿、QQ 翡翠绿；关闭播放器后自动隐藏组件；
- **可折叠像素音符方块**：点击切歌条最右侧 **`–`** 缩成角落一颗 `24×24` 像素音符块，悬停偷看歌名，点击重新展开；
- **放歌热舞动画**：音乐播放时紫猫和白龙会跟着节拍摇摆迈步跳起、飘出彩色像素音符 `♪ ♫`！

### 3. 🎀 宠物小衣橱、🍓 投喂小零食 & 🌸 樱花马卡龙配色
- **🎀 宠物小衣橱**：樱花粉蝴蝶结 / 头顶嫩芽小花 / 迷你小皇冠 / 萌宠耳麦随时换装；
- **🎨 氛围光环配色**：支持经典 **`✨ 黑曜紫金`** 与温柔治愈的 **`🌸 樱花马卡龙`**；
- **🍓 投喂小零食**：投喂甜草莓 / 珍珠奶茶 / 小鱼干，看两只小可爱跑过来一口口啃完冒爱心；
- **✨ 丰富手势**：左键直接拖动到桌面右上角/左上角/副屏（靠边自动微磁吸）、单击跳跃、双击技能彩蛋（紫猫星辰烟花 / 白龙喷火苗）、头顶左右晃鼠标「摸头」冒爱心。

### 4. 🐧 QQ & 💬 微信前台停留彩蛋（100% 隐私安全）
- 仅检测当前前台窗口进程名（`QQ` / `TIM`、`Weixin` / `WeChat`），**绝不读取任何窗口标题或聊天内容**（详见 [SECURITY.md](SECURITY.md)）；
- 连续停留默认 15 秒（菜单可调或关闭），召唤红围巾 **QQ 像素小企鹅** 或 **微信翠绿双气泡精灵** 上台互动（空闲开茶话会，干活时递热咖啡加油 / 顶未读红点 `1` 催更）。

### 5. 💚 稳健、省电与健康关怀
- **零外部依赖**：纯原生 C# / WPF `SoftwareOnly`，全冻结缓存画刷与字体，零逐帧几何/句柄泄漏；
- **全屏自动隐藏省电**：全屏游戏、电影或 PPT 时自动隐藏并将占用降至近 `0%` CPU；
- **💧 久坐喝水护眼提醒 & 📊 今日战报面板**：早中晚暖心问候、每 45 分钟多句轮换喝水护眼气泡，右键可随时查看今日 AI 工作时长、消灭 Bug 数与内存体检。

---

## 快速开始

### 方式一：直接下载便携包（推荐）
前往右侧 **Releases** 页面下载 `AI-Desktop-Pets-vX.X-Portable.zip`，解压后直接双击 **`启动桌宠.bat`** 即可使用！  
*(可选双击 `开启增强监听(可选).bat` 接入 Antigravity / Codex 官方 Hooks，实现毫秒级响应与 Codex 审批蹦跳提醒。)*

### 方式二：从源码一键本地编译（零 SDK 依赖）
任何 Windows 10 / 11 电脑均自带 `.NET Framework` 编译器，克隆仓库后直接运行：

```powershell
# 编译 AiDesktopPets.exe 与 pet-hook.exe
powershell -ExecutionPolicy Bypass -File .\build.ps1

# （可选）自动检测并安装 Antigravity / Codex 生命周期 Hooks（自动备份原配置）
powershell -ExecutionPolicy Bypass -File .\install-hooks.ps1

# 启动桌宠
.\start-pets.bat

# （可选）打包成可分享的绿色便携 ZIP
powershell -ExecutionPolicy Bypass -File .\package.ps1
```

---

## 安全、隐私与开源协议

- **纯本地离线运行**：不联网、无统计上报、不读取聊天记录；唯一通信为本地回环 `127.0.0.1:47831` UDP（接收 `pet-hook.exe` 生命周期事件），详见 [SECURITY.md](SECURITY.md)。
- **开源协议**：采用 [MIT License](LICENSE)，所有代码与像素点阵动画均为独立原创编写。
