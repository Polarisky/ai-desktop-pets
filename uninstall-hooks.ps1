$ErrorActionPreference = "Stop"

$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Write-JsonNoBom([string]$Path, $Obj) {
    $json = $Obj | ConvertTo-Json -Depth 12
    [System.IO.File]::WriteAllText($Path, $json + "`n", $Utf8NoBom)
}

# 1. Clean Antigravity hooks.json
$AgyHooksPath = Join-Path $env:USERPROFILE ".gemini\config\hooks.json"
if (Test-Path $AgyHooksPath) {
    $raw = Get-Content -Path $AgyHooksPath -Raw -Encoding UTF8
    $parsed = $raw | ConvertFrom-Json
    $agyRoot = [ordered]@{}
    foreach ($prop in $parsed.PSObject.Properties) {
        if ($prop.Name -ne "ai-desktop-pets") {
            $agyRoot[$prop.Name] = $prop.Value
        }
    }
    if ($agyRoot.Count -eq 0) {
        Remove-Item -Path $AgyHooksPath -Force
        Write-Host "[OK] 已移除空的 Antigravity hooks.json"
    } else {
        Write-JsonNoBom $AgyHooksPath $agyRoot
        Write-Host "[OK] 已从 Antigravity hooks.json 移除 ai-desktop-pets（保留其他配置）"
    }
} else {
    Write-Host "[跳过] 未找到 Antigravity hooks.json"
}

# 2. Clean Codex hooks.json
$CodexHooksPath = Join-Path $env:USERPROFILE ".codex\hooks.json"
if (Test-Path $CodexHooksPath) {
    $raw = Get-Content -Path $CodexHooksPath -Raw -Encoding UTF8
    $parsed = $raw | ConvertFrom-Json
    $codexRoot = [ordered]@{}
    $remainingHookEvents = 0

    foreach ($prop in $parsed.PSObject.Properties) {
        if ($prop.Name -eq "hooks" -and $prop.Value) {
            $hMap = [ordered]@{}
            foreach ($evProp in $prop.Value.PSObject.Properties) {
                $kept = @()
                foreach ($entry in @($evProp.Value)) {
                    $isOurs = $false
                    if ($entry.hooks) {
                        foreach ($h in @($entry.hooks)) {
                            if ($h.command -and ($h.command -like "*pet-hook.exe*")) {
                                $isOurs = $true
                            }
                        }
                    }
                    if (-not $isOurs) { $kept += $entry }
                }
                if ($kept.Count -gt 0) {
                    $hMap[$evProp.Name] = $kept
                    $remainingHookEvents++
                }
            }
            if ($remainingHookEvents -gt 0) {
                $codexRoot["hooks"] = $hMap
            }
        } else {
            $codexRoot[$prop.Name] = $prop.Value
        }
    }

    if ($codexRoot.Count -eq 0) {
        Remove-Item -Path $CodexHooksPath -Force
        Write-Host "[OK] 已移除空的 Codex hooks.json"
    } else {
        Write-JsonNoBom $CodexHooksPath $codexRoot
        Write-Host "[OK] 已从 Codex hooks.json 移除桌宠钩子（保留其他配置）"
    }
} else {
    Write-Host "[跳过] 未找到 Codex hooks.json"
}

# 3. Clean Claude Code settings.json (only removes pet-hook.exe entries; preserves all user settings!)
$ClaudeSettingsPath = Join-Path $env:USERPROFILE ".claude\settings.json"
if (Test-Path $ClaudeSettingsPath) {
    $raw = Get-Content -Path $ClaudeSettingsPath -Raw -Encoding UTF8
    $parsed = $raw | ConvertFrom-Json
    $claudeRoot = [ordered]@{}
    $remainingClaudeHooks = 0

    foreach ($prop in $parsed.PSObject.Properties) {
        if ($prop.Name -eq "hooks" -and $prop.Value) {
            $hMap = [ordered]@{}
            foreach ($evProp in $prop.Value.PSObject.Properties) {
                $kept = @()
                foreach ($entry in @($evProp.Value)) {
                    $isOurs = $false
                    if ($entry.hooks) {
                        foreach ($h in @($entry.hooks)) {
                            if ($h.command -and ($h.command -like "*pet-hook.exe*")) { $isOurs = $true }
                        }
                    }
                    if (-not $isOurs) { $kept += $entry }
                }
                if ($kept.Count -gt 0) {
                    $hMap[$evProp.Name] = $kept
                    $remainingClaudeHooks++
                }
            }
            if ($remainingClaudeHooks -gt 0) { $claudeRoot["hooks"] = $hMap }
        } else {
            $claudeRoot[$prop.Name] = $prop.Value
        }
    }

    Write-JsonNoBom $ClaudeSettingsPath $claudeRoot
    Write-Host "[OK] 已从 Claude Code settings.json 移除桌宠钩子（保留其他配置）"
} else {
    Write-Host "[跳过] 未找到 Claude Code settings.json"
}

# 4. Clean DeepSeekHarness hooks.json
$DshRootDir = if ($env:DSH_HOME) { $env:DSH_HOME } else { Join-Path $env:USERPROFILE ".dsh" }
$DshHooksPath = Join-Path $DshRootDir "hooks.json"
if (Test-Path $DshHooksPath) {
    $raw = Get-Content -Path $DshHooksPath -Raw -Encoding UTF8
    $parsed = $raw | ConvertFrom-Json
    $dshRoot = [ordered]@{}
    $remainingDshHooks = 0
    foreach ($prop in $parsed.PSObject.Properties) {
        if ($prop.Name -eq "hooks" -and $prop.Value) {
            $hMap = [ordered]@{}
            foreach ($evProp in $prop.Value.PSObject.Properties) {
                $kept = @()
                foreach ($entry in @($evProp.Value)) {
                    $isOurs = $false
                    if ($entry.hooks) {
                        foreach ($h in @($entry.hooks)) {
                            if ($h.command -and ($h.command -like "*pet-hook.exe*")) { $isOurs = $true }
                        }
                    }
                    if (-not $isOurs) { $kept += $entry }
                }
                if ($kept.Count -gt 0) { $hMap[$evProp.Name] = $kept; $remainingDshHooks++ }
            }
            if ($remainingDshHooks -gt 0) { $dshRoot["hooks"] = $hMap }
        } else {
            $dshRoot[$prop.Name] = $prop.Value
        }
    }
    if ($dshRoot.Count -eq 0) {
        Remove-Item -Path $DshHooksPath -Force
        Write-Host "[OK] 已移除空的 DeepSeekHarness hooks.json"
    } else {
        Write-JsonNoBom $DshHooksPath $dshRoot
        Write-Host "[OK] 已从 DeepSeekHarness hooks.json 移除桌宠钩子（保留其他配置）"
    }
} else {
    Write-Host "[跳过] 未找到 DeepSeekHarness hooks.json"
}

Write-Host "卸载完成，桌宠仍可通过只读本地日志继续监听。"
