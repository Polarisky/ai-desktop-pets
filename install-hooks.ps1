$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
# Support running both from repo root (./bin/pet-hook.exe) and portable bin/ folder (./pet-hook.exe)
$HookExe = Join-Path $Root "pet-hook.exe"
if (-not (Test-Path $HookExe)) {
    $HookExe = Join-Path (Join-Path $Root "bin") "pet-hook.exe"
}
if (-not (Test-Path $HookExe)) {
    throw "未找到 pet-hook.exe ，请确保完整解压了压缩包。"
}
$HookExe = (Resolve-Path $HookExe).Path

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$Stamp = Get-Date -Format "yyyyMMdd-HHmmss"

function Write-JsonNoBom([string]$Path, $Obj) {
    $dir = Split-Path -Parent $Path
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $json = $Obj | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($Path, $json + "`n", $Utf8NoBom)
}

function Backup-IfExists([string]$Path) {
    if (Test-Path $Path) {
        $bak = "$Path.bak-$Stamp"
        Copy-Item -Path $Path -Destination $bak -Force
        Write-Host "  已备份原配置: $bak"
    }
}

$installedCount = 0

# ==========================================================
# 1. Antigravity Global Hooks: ~/.gemini/config/hooks.json
# ==========================================================
$GeminiRoot = Join-Path $env:USERPROFILE ".gemini"
if (Test-Path $GeminiRoot) {
    $AgyHooksPath = Join-Path $GeminiRoot "config\hooks.json"
    Backup-IfExists $AgyHooksPath

    $agyRoot = [ordered]@{}
    if (Test-Path $AgyHooksPath) {
        try {
            $raw = Get-Content -Path $AgyHooksPath -Raw -Encoding UTF8
            if (-not [string]::IsNullOrWhiteSpace($raw)) {
                $parsed = $raw | ConvertFrom-Json
                foreach ($prop in $parsed.PSObject.Properties) {
                    $agyRoot[$prop.Name] = $prop.Value
                }
            }
        } catch {
            Write-Warning "读取现有 Antigravity hooks.json 失败，已备份并重新生成。"
        }
    }

    $cmdPrefix = "`"$HookExe`" antigravity"
    $agyRoot["ai-desktop-pets"] = [ordered]@{
        enabled = $true
        SessionStart = @(
            [ordered]@{ type = "command"; command = "$cmdPrefix SessionStart"; timeout = 5 }
        )
        PreInvocation = @(
            [ordered]@{ type = "command"; command = "$cmdPrefix PreInvocation"; timeout = 5 }
        )
        PostInvocation = @(
            [ordered]@{ type = "command"; command = "$cmdPrefix PostInvocation"; timeout = 5 }
        )
        PreToolUse = @(
            [ordered]@{
                matcher = "*"
                hooks = @(
                    [ordered]@{ type = "command"; command = "$cmdPrefix PreToolUse"; timeout = 5 }
                )
            }
        )
        PostToolUse = @(
            [ordered]@{
                matcher = "*"
                hooks = @(
                    [ordered]@{ type = "command"; command = "$cmdPrefix PostToolUse"; timeout = 5 }
                )
            }
        )
        Stop = @(
            [ordered]@{ type = "command"; command = "$cmdPrefix Stop"; timeout = 5 }
        )
    }

    Write-JsonNoBom $AgyHooksPath $agyRoot
    Write-Host "[OK] 已配置 Antigravity Hooks: $AgyHooksPath"
    $installedCount++
} else {
    Write-Host "[跳过] 本机未检测到 Antigravity (~/.gemini)"
}

# ==========================================================
# 2. Codex Global Hooks: ~/.codex/hooks.json (绝不修改 config.toml 的 notify!)
# ==========================================================
$CodexRootDir = Join-Path $env:USERPROFILE ".codex"
if (Test-Path $CodexRootDir) {
    $CodexHooksPath = Join-Path $CodexRootDir "hooks.json"
    Backup-IfExists $CodexHooksPath

    $codexRoot = [ordered]@{ hooks = [ordered]@{} }
    if (Test-Path $CodexHooksPath) {
        try {
            $raw = Get-Content -Path $CodexHooksPath -Raw -Encoding UTF8
            if (-not [string]::IsNullOrWhiteSpace($raw)) {
                $parsed = $raw | ConvertFrom-Json
                foreach ($prop in $parsed.PSObject.Properties) {
                    if ($prop.Name -eq "hooks" -and $prop.Value) {
                        $hMap = [ordered]@{}
                        foreach ($evProp in $prop.Value.PSObject.Properties) {
                            $hMap[$evProp.Name] = @($evProp.Value)
                        }
                        $codexRoot["hooks"] = $hMap
                    } else {
                        $codexRoot[$prop.Name] = $prop.Value
                    }
                }
            }
        } catch {
            Write-Warning "读取现有 Codex hooks.json 失败，已备份并重新生成。"
        }
    }

    $codexEvents = @(
        "SessionStart",
        "UserPromptSubmit",
        "PreToolUse",
        "PostToolUse",
        "PermissionRequest",
        "Stop",
        "Interrupt",
        "SessionEnd"
    )

    foreach ($ev in $codexEvents) {
        $existingList = @()
        if ($codexRoot["hooks"].Contains($ev)) {
            foreach ($entry in @($codexRoot["hooks"][$ev])) {
                $isOurs = $false
                if ($entry.hooks) {
                    foreach ($h in @($entry.hooks)) {
                        if ($h.command -and ($h.command -like "*pet-hook.exe*")) {
                            $isOurs = $true
                        }
                    }
                }
                if (-not $isOurs) {
                    $existingList += $entry
                }
            }
        }

        $ourGroup = [ordered]@{
            matcher = ".*"
            hooks = @(
                [ordered]@{
                    type = "command"
                    command = "`"$HookExe`" codex $ev"
                    timeout = 5
                }
            )
        }
        $existingList += $ourGroup
        $codexRoot["hooks"][$ev] = $existingList
    }

    Write-JsonNoBom $CodexHooksPath $codexRoot
    Write-Host "[OK] 已配置 Codex Hooks: $CodexHooksPath"
    $installedCount++
} else {
    Write-Host "[跳过] 本机未检测到 Codex (~/.codex)"
}

# ==========================================================
# 3. Claude Code Global Hooks: ~/.claude/settings.json
# ==========================================================
$ClaudeRootDir = Join-Path $env:USERPROFILE ".claude"
if (Test-Path $ClaudeRootDir) {
    $ClaudeSettingsPath = Join-Path $ClaudeRootDir "settings.json"
    Backup-IfExists $ClaudeSettingsPath

    $claudeRoot = [ordered]@{}
    if (Test-Path $ClaudeSettingsPath) {
        try {
            $raw = Get-Content -Path $ClaudeSettingsPath -Raw -Encoding UTF8
            if (-not [string]::IsNullOrWhiteSpace($raw)) {
                $parsed = $raw | ConvertFrom-Json
                foreach ($prop in $parsed.PSObject.Properties) {
                    if ($prop.Name -eq "hooks" -and $prop.Value) {
                        $hMap = [ordered]@{}
                        foreach ($evProp in $prop.Value.PSObject.Properties) {
                            $hMap[$evProp.Name] = @($evProp.Value)
                        }
                        $claudeRoot["hooks"] = $hMap
                    } else {
                        $claudeRoot[$prop.Name] = $prop.Value
                    }
                }
            }
        } catch {
            Write-Warning "读取现有 Claude settings.json 失败，已备份并跳过以保护原配置。"
            $claudeRoot = $null
        }
    }

    if ($null -ne $claudeRoot) {
        if (-not $claudeRoot.Contains("hooks")) { $claudeRoot["hooks"] = [ordered]@{} }
        $claudeEvents = @(
            "SessionStart",
            "UserPromptSubmit",
            "PreToolUse",
            "PostToolUse",
            "Notification",
            "Stop",
            "SessionEnd"
        )
        foreach ($ev in $claudeEvents) {
            $existingList = @()
            if ($claudeRoot["hooks"].Contains($ev)) {
                foreach ($entry in @($claudeRoot["hooks"][$ev])) {
                    $isOurs = $false
                    if ($entry.hooks) {
                        foreach ($h in @($entry.hooks)) {
                            if ($h.command -and ($h.command -like "*pet-hook.exe*")) { $isOurs = $true }
                        }
                    }
                    if (-not $isOurs) { $existingList += $entry }
                }
            }
            $ourGroup = [ordered]@{
                matcher = ""
                hooks = @(
                    [ordered]@{
                        type = "command"
                        command = "`"$HookExe`" claude $ev"
                        timeout = 5
                    }
                )
            }
            $existingList += $ourGroup
            $claudeRoot["hooks"][$ev] = $existingList
        }
        Write-JsonNoBom $ClaudeSettingsPath $claudeRoot
        Write-Host "[OK] 已配置 Claude Code Hooks: $ClaudeSettingsPath"
        $installedCount++
    }
} else {
    Write-Host "[跳过] 本机未检测到 Claude Code (~/.claude)"
}

# ==========================================================
# 4. DeepSeekHarness (dsh) Claude-Compatible Hook Bridge: ~/.dsh/hooks.json
# ==========================================================
$DshRootDir = if ($env:DSH_HOME) { $env:DSH_HOME } else { Join-Path $env:USERPROFILE ".dsh" }
if (Test-Path $DshRootDir) {
    $DshHooksPath = Join-Path $DshRootDir "hooks.json"
    Backup-IfExists $DshHooksPath

    $dshRoot = [ordered]@{ hooks = [ordered]@{} }
    if (Test-Path $DshHooksPath) {
        try {
            $raw = Get-Content -Path $DshHooksPath -Raw -Encoding UTF8
            if (-not [string]::IsNullOrWhiteSpace($raw)) {
                $parsed = $raw | ConvertFrom-Json
                foreach ($prop in $parsed.PSObject.Properties) {
                    if ($prop.Name -eq "hooks" -and $prop.Value) {
                        $hMap = [ordered]@{}
                        foreach ($evProp in $prop.Value.PSObject.Properties) { $hMap[$evProp.Name] = @($evProp.Value) }
                        $dshRoot["hooks"] = $hMap
                    } else {
                        $dshRoot[$prop.Name] = $prop.Value
                    }
                }
            }
        } catch {
            Write-Warning "读取现有 DeepSeekHarness hooks.json 失败，已备份并跳过。"
            $dshRoot = $null
        }
    }

    if ($null -ne $dshRoot) {
        $dshEvents = @("SessionStart", "UserPromptSubmit", "PreToolUse", "PostToolUse", "Notification", "Stop", "SessionEnd")
        foreach ($ev in $dshEvents) {
            $existingList = @()
            if ($dshRoot["hooks"].Contains($ev)) {
                foreach ($entry in @($dshRoot["hooks"][$ev])) {
                    $isOurs = $false
                    if ($entry.hooks) {
                        foreach ($h in @($entry.hooks)) {
                            if ($h.command -and ($h.command -like "*pet-hook.exe*")) { $isOurs = $true }
                        }
                    }
                    if (-not $isOurs) { $existingList += $entry }
                }
            }
            $existingList += [ordered]@{
                matcher = ""
                hooks = @(
                    [ordered]@{ type = "command"; command = "`"$HookExe`" deepseek $ev"; timeout = 5 }
                )
            }
            $dshRoot["hooks"][$ev] = $existingList
        }
        Write-JsonNoBom $DshHooksPath $dshRoot
        Write-Host "[OK] 已配置 DeepSeekHarness Hooks: $DshHooksPath"
        $installedCount++
    }
} else {
    Write-Host "[跳过] 本机未检测到 DeepSeekHarness (~/.dsh)"
}

if ($installedCount -gt 0) {
    Write-Host ""
    Write-Host "完成！已自动保护原有配置。桌宠同时开启本地日志兜底监听，直接启动即可体验！"
} else {
    Write-Host ""
    Write-Host "提示：当前电脑尚未检测到 Antigravity / Codex / Claude Code / DeepSeekHarness 配置目录。"
    Write-Host "桌宠依然可以直接运行（支持音乐切歌跳舞、QQ/微信互动与动画预览），安装 AI 工具后重新运行本脚本即可接入实时监听！"
}
