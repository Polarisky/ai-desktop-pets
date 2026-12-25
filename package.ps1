$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Version = "v2.5.0"
$PkgName = "AI-Desktop-Pets-$Version-Portable"
$ReleaseRoot = Join-Path $Root "release"
$StageDir = Join-Path $ReleaseRoot $PkgName
$StageBin = Join-Path $StageDir "bin"
$ZipPath  = Join-Path $ReleaseRoot "$PkgName.zip"

# 1. Fresh clean build
Write-Host "=== [1/3] 编译最新 Release 二进制 ===" -ForegroundColor Cyan
powershell -ExecutionPolicy Bypass -File (Join-Path $Root "build.ps1")
if ($LASTEXITCODE -ne 0) { throw "编译失败" }

# 2. Assemble clean portable distribution directory
Write-Host "=== [2/3] 组装绿色免安装分发目录 ===" -ForegroundColor Cyan
if (Test-Path $StageDir) { Remove-Item $StageDir -Recurse -Force }
if (Test-Path $ZipPath)  { Remove-Item $ZipPath -Force }
New-Item -ItemType Directory -Path $StageBin -Force | Out-Null

Copy-Item (Join-Path $Root "bin\AiDesktopPets.exe") $StageBin -Force
Copy-Item (Join-Path $Root "bin\pet-hook.exe")      $StageBin -Force
Copy-Item (Join-Path $Root "install-hooks.ps1")     $StageBin -Force
Copy-Item (Join-Path $Root "uninstall-hooks.ps1")   $StageBin -Force

$Utf8Bom = New-Object System.Text.UTF8Encoding($true)
$AsciiEnc = [System.Text.Encoding]::ASCII

# Launch script
$startBat = "@echo off`r`nstart `"`" `"%~dp0bin\AiDesktopPets.exe`"`r`n"
[System.IO.File]::WriteAllText((Join-Path $StageDir "启动桌宠.bat"), $startBat, $AsciiEnc)

# Optional enhanced listener setup script
$installBat = "@echo off`r`nchcp 65001 >nul`r`npowershell -ExecutionPolicy Bypass -File `"%~dp0bin\install-hooks.ps1`"`r`necho.`r`npause`r`n"
[System.IO.File]::WriteAllText((Join-Path $StageDir "开启增强监听(可选).bat"), $installBat, $AsciiEnc)

# Uninstall enhanced listener script
$uninstallBat = "@echo off`r`nchcp 65001 >nul`r`npowershell -ExecutionPolicy Bypass -File `"%~dp0bin\uninstall-hooks.ps1`"`r`necho.`r`npause`r`n"
[System.IO.File]::WriteAllText((Join-Path $StageDir "卸载增强监听.bat"), $uninstallBat, $AsciiEnc)

# Warm, zero-jargon Quick-Start User Card (UTF-8 BOM for Windows Notepad)
$guide = @"
============================================================
  ✨ AI 像素小桌宠 $Version · 紫猫 & 白龙 & 小螃蟹 & 蓝鲸 使用小卡片 ✨
  绿色免安装 · 随用随现最多四宠同台 · 中英双语 · 温柔陪伴每一天
============================================================

【一、怎么开始玩？（超简单！）】
  1. 先把整个压缩包解压到一个固定文件夹里（不要直接在压缩包里双击哦）。
  2. 直接双击「启动桌宠.bat」就能马上召唤像素小宠物啦！
     * 「随用随现」模式（默认）：电脑上只开了 1 个 AI（比如仅开 Codex 或仅开 Antigravity），
       桌面就干干净净只显示 1 只对应宠物；同时启动 2 / 3 / 4 个 AI 时，对应的 紫猫 / 白龙 / 小螃蟹 / 蓝鲸
       会自动跳上舞台同台并肩作战！
     * 自动联动 网易云音乐 / 汽水音乐 / QQ 音乐！
  3. （可选）如果想让反应更灵敏——比如 AI 等你点确认时立刻蹦起来提醒——
     顺手双击一下「开启增强监听(可选).bat」就行；
     随时双击「卸载增强监听.bat」可以一键干干净净恢复原样。
  4. 右键点击小宠物打开「⚙️ 偏好设置」可一站式切换：
     舞台阵容（随用随现 / 四宠常驻同台 / 经典双宠）、中英双语、迷你番茄钟与小衣橱！

【二、超好玩的小手势 & 互动彩蛋】
  💖 摸摸头
     把鼠标放在紫猫或小白龙的头顶左右轻轻晃几下，
     它们会眯起 ^ ^ 开心眼、脸红红地冒出一串小爱心！

  ⭐ 单击 & 双击小技能
     - 点一下宠物：开心地原地跳起来冒星星～
     - 快速双击宠物：触发专属小技能！
       紫猫会放一片星辰烟花，小白龙会俏皮地喷出小火苗！

  🎀 宠物小衣橱 & 樱花马卡龙配色
     右键点击小宠物（或电脑右下角的小紫猫图标）：
     - 打开「🎀 宠物小衣橱」，随时换上：
       樱花粉蝴蝶结 / 头顶嫩芽小花 / 迷你小皇冠 / 萌宠耳麦！
     - 打开「🎨 氛围光环配色」，可以切换超温柔的「🌸 樱花马卡龙」光环！

  🍓 投喂小零食
     右键点「🍓 投喂小零食」，可以给它们喂：
     甜草莓、珍珠奶茶、小鱼干！看两只小可爱开开心心享用美食～

  🤝 多宠同台大戏 & 可选单助手伴跑
     同时启动 2~4 个 AI 干活时，它们会自动穿上盔甲打小怪、搭小火箭、变魔法、打乒乓！
     如果只用 1 个 AI（如仅用 Codex），默认安静展示 1 只小白龙独自抱着小电脑敲代码；
     想热闹一点的话，去右键「⚙️ 偏好设置 → 勾选 🤝 单助手伴跑组队」，紫猫就会来陪跑组队哦～
     右键「🎭 动画点播 / 预览模式」也可以随时点播单宠或多宠小剧场～

  🎵 听歌切歌 & 跟着节拍跳舞
     - 打开 网易云音乐 / 汽水音乐 / QQ 音乐 时，桌宠下方会自动浮出迷你切歌条
       （关掉音乐软件它就会乖乖消失，完全不占桌面）；
     - 嫌切歌条占地方？点最右侧的「–」，它会缩成一颗小巧可爱的音符方块，
       想切歌时再点一下就能重新展开；
     - 放歌时紫猫和小白龙会跟着节拍摇摆跳舞、飘彩色小音符 ♪ ♫！

  🐧 QQ & 💬 微信小伙伴串门
     - 在 QQ 或微信窗口停留满 15 秒，红围巾小企鹅或微信双气泡小伙伴会悄悄跑来串门！
       （放心，绝对不会看任何聊天内容，只知道你正在用 QQ 或微信～）
     - 宠物闲着时大家一起开茶话会，忙着干活时小企鹅会递热咖啡打气、小气泡会蹦跳催更～

  📍 随便放哪里都可以
     - 左键按住小宠物或音乐条空白处拖动，就能挪到桌面右上角、左上角或副屏任意位置
       （靠边还会轻轻贴齐，也可以在右键菜单里一键选位置或调大小）；
     - 按住 Alt 键拖动，可以单独拎起一只小可爱玩耍！

【三、贴心省电 & 温柔关怀】
  🎬 全屏自动隐藏省电
     全屏看剧、看电影、玩游戏或放 PPT 时，两只小家伙会自动悄悄躲起来不打扰你，
     退出全屏后再乖乖回来继续陪你。

  💧 温柔喝水 & 护眼小提醒
     默认每 45 分钟会轻声提醒你喝口温水、看看远处、伸个懒腰，
     不同时段打开桌宠还有专属的早安 / 午安 / 晚安小问候，深夜也会提醒早点休息哦～
     （右键菜单里可以自由调整提醒间隔，也可以关闭或先点一下试看～）

【四、不想玩了怎么彻底清理？】
  1. 如果之前点过增强监听，先双击「卸载增强监听.bat」恢复原样；
  2. 右键小宠物取消「🚀 开机自动启动」，然后点「❌ 退出桌宠」；
  3. 直接删掉整个文件夹就行，干干净净不留任何痕迹！
"@
[System.IO.File]::WriteAllText((Join-Path $StageDir "使用小卡片.txt"), $guide, $Utf8Bom)

# 3. Zip into portable archive
Write-Host "=== [3/3] 生成可分享压缩包 $ZipPath ===" -ForegroundColor Cyan
Compress-Archive -Path $StageDir -DestinationPath $ZipPath -CompressionLevel Optimal -Force

Write-Host ""
Write-Host "打包完成！" -ForegroundColor Green
Get-Item $ZipPath | Select-Object Name, Length, FullName | Format-Table -AutoSize
Get-ChildItem $StageDir -Recurse -File | Select-Object Name, Length | Format-Table -AutoSize
