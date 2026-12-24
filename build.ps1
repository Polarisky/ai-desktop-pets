$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$Src  = Join-Path $Root "src"
$Bin  = Join-Path $Root "bin"
if (-not (Test-Path $Bin)) { New-Item -ItemType Directory -Path $Bin | Out-Null }

$Fw  = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$Wpf = Join-Path $Fw "WPF"
$Csc = Join-Path $Fw "csc.exe"

if (-not (Test-Path $Csc)) {
    throw "未找到 .NET Framework 编译器: $Csc"
}

# Locate WinRT metadata on both Windows 10/11 Desktop and GitHub Actions windows-latest runners
$WinRtRefs = @()
$SysWinMd = "C:\Windows\System32\WinMetadata"
$FoundMd = Join-Path $SysWinMd "Windows.Foundation.winmd"
$MediaMd = Join-Path $SysWinMd "Windows.Media.winmd"

if ((Test-Path $FoundMd) -and (Test-Path $MediaMd)) {
    $WinRtRefs += "/r:$FoundMd"
    $WinRtRefs += "/r:$MediaMd"
} else {
    $kitUnion = "C:\Program Files (x86)\Windows Kits\10\UnionMetadata"
    $unionWinmd = $null
    if (Test-Path $kitUnion) {
        $unionWinmd = Get-ChildItem $kitUnion -Recurse -Filter "Windows.winmd" -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending |
            Select-Object -First 1 -ExpandProperty FullName
    }
    if ($unionWinmd) {
        Write-Host "使用 Windows SDK UnionMetadata: $unionWinmd" -ForegroundColor DarkGray
        $WinRtRefs += "/r:$unionWinmd"
    } else {
        throw "未找到 WinRT 元数据 (Windows.Media.winmd 或 Windows Kits UnionMetadata)"
    }
}

Write-Host "[1/2] 编译 Hook 极速上报器 pet-hook.exe ..." -ForegroundColor Cyan
$HookExe = Join-Path $Bin "pet-hook.exe"
& $Csc /nologo /optimize+ /target:exe /platform:anycpu `
    /out:$HookExe `
    /r:"$Fw\System.dll" `
    (Join-Path $Src "HookAssemblyInfo.cs") `
    (Join-Path $Src "HookNotifier.cs")
if ($LASTEXITCODE -ne 0) { throw "pet-hook.exe 编译失败 (exit $LASTEXITCODE)" }

Write-Host "[2/2] 编译桌面宠物主程序 AiDesktopPets.exe v2.4.0 ..." -ForegroundColor Cyan
$AppExe = Join-Path $Bin "AiDesktopPets.exe"
$AppArgs = @(
    "/nologo", "/optimize+", "/target:winexe", "/platform:anycpu",
    "/out:$AppExe",
    "/r:$Fw\System.dll",
    "/r:$Fw\System.Core.dll",
    "/r:$Fw\System.Drawing.dll",
    "/r:$Fw\System.Windows.Forms.dll",
    "/r:$Fw\System.Web.Extensions.dll",
    "/r:$Fw\System.Xaml.dll",
    "/r:$Fw\System.Runtime.dll",
    "/r:$Wpf\WindowsBase.dll",
    "/r:$Wpf\PresentationCore.dll",
    "/r:$Wpf\PresentationFramework.dll"
) + $WinRtRefs + @(
    (Join-Path $Src "AssemblyInfo.cs"),
    (Join-Path $Src "AgentRegistry.cs"),
    (Join-Path $Src "L10n.cs"),
    (Join-Path $Src "PetCommon.cs"),
    (Join-Path $Src "FullscreenDetector.cs"),
    (Join-Path $Src "PixelArt.cs"),
    (Join-Path $Src "PixelArtExtras.cs"),
    (Join-Path $Src "PetEntity.cs"),
    (Join-Path $Src "SynergyTheatre.cs"),
    (Join-Path $Src "StageEngine.cs"),
    (Join-Path $Src "StateMonitor.cs"),
    (Join-Path $Src "MusicMonitor.cs"),
    (Join-Path $Src "AppPresenceMonitor.cs"),
    (Join-Path $Src "UpdateChecker.cs"),
    (Join-Path $Src "StatsWindow.cs"),
    (Join-Path $Src "SettingsWindow.cs"),
    (Join-Path $Src "MainWindow.cs"),
    (Join-Path $Src "Program.cs")
)

& $Csc @AppArgs
if ($LASTEXITCODE -ne 0) { throw "AiDesktopPets.exe 编译失败 (exit $LASTEXITCODE)" }

Write-Host "编译成功！" -ForegroundColor Green
Get-Item $HookExe, $AppExe | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize
