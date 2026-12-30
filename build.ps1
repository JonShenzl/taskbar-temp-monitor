# Copyright (c) 2026 Jon.Shen (Jon.Shen@Foxmail.com)
# Free to copy and modify; commercial use prohibited; attribution required when redistributing.
# Build TaskbarTempMonitor, Uninstall.exe and the Setup package, staged into dist\.
param(
    [string]$OutputDir = (Join-Path $PSScriptRoot 'dist'),
    [switch]$Zip
)

$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fx 'csc.exe'
if (-not (Test-Path $csc)) {
    throw 'csc.exe (.NET Framework 4.x) was not found. Windows 10/11 is required.'
}

$version = '1.3.1'
New-Item -ItemType Directory -Force $OutputDir | Out-Null
$icon = Join-Path $PSScriptRoot 'src\app.ico'
$manifest = Join-Path $PSScriptRoot 'src\app.manifest'

# 1. 主程序
$exe = Join-Path $OutputDir 'TaskbarTempMonitor.exe'
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ `
    "/out:$exe" `
    "/win32icon:$icon" `
    "/win32manifest:$manifest" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll `
    "/r:$PSScriptRoot\lib\LibreHardwareMonitorLib.dll" `
    "$PSScriptRoot\src\TaskbarTempMonitor.cs"

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed (csc exit code $LASTEXITCODE)"
}

# 2. 发布文件
$stage = @(
    @{ Src = 'TaskbarTempMonitor_AutoStart_Enable.reg'; Dst = 'TaskbarTempMonitor_AutoStart_Enable.reg' },
    @{ Src = 'TaskbarTempMonitor_AutoStart_Disable.reg'; Dst = 'TaskbarTempMonitor_AutoStart_Disable.reg' },
    @{ Src = 'README.md'; Dst = 'README.md' },
    @{ Src = 'LICENSE'; Dst = 'LICENSE' }
)
foreach ($item in $stage) {
    $srcPath = Join-Path $PSScriptRoot $item.Src
    if (Test-Path $srcPath) {
        Copy-Item -LiteralPath $srcPath -Destination (Join-Path $OutputDir $item.Dst) -Force
    }
}
# LibreHardwareMonitorLib 及运行依赖、PawnIO 安装包与许可
Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'lib') -File | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $OutputDir $_.Name) -Force
}

# 3. 卸载程序
$uninstaller = Join-Path $OutputDir 'Uninstall.exe'
& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ `
    "/out:$uninstaller" `
    "/win32icon:$icon" `
    "/win32manifest:$manifest" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    "$PSScriptRoot\src\Uninstaller.cs" `
    "$PSScriptRoot\src\SetupCommon.cs"
if ($LASTEXITCODE -ne 0) {
    throw "Uninstaller compilation failed (csc exit code $LASTEXITCODE)"
}

# 4. 安装包：把 dist 里的程序文件打进 payload.zip 并嵌入安装程序
$setupName = "TaskbarTempMonitor_v{0}_Setup.exe" -f $version
$setupExe = Join-Path $OutputDir $setupName
if (Test-Path $setupExe) { Remove-Item -LiteralPath $setupExe -Force }

$payloadFiles = Get-ChildItem -LiteralPath $OutputDir -File | Where-Object {
    $_.Extension -ne '.zip' -and $_.Extension -ne '.rar' -and $_.Name -notlike '*_Setup*.exe'
}
$payloadZip = Join-Path $env:TEMP 'TaskbarTempMonitor_payload.zip'
if (Test-Path $payloadZip) { Remove-Item -LiteralPath $payloadZip -Force }
Compress-Archive -Path ($payloadFiles | ForEach-Object { $_.FullName }) -DestinationPath $payloadZip -Force

& $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ `
    "/out:$setupExe" `
    "/win32icon:$icon" `
    "/win32manifest:$manifest" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll `
    "/resource:$payloadZip,payload.zip" `
    "$PSScriptRoot\src\Installer.cs" `
    "$PSScriptRoot\src\SetupCommon.cs"
$setupExit = $LASTEXITCODE
Remove-Item -LiteralPath $payloadZip -Force -ErrorAction SilentlyContinue
if ($setupExit -ne 0) {
    throw "Setup compilation failed (csc exit code $setupExit)"
}

# 5. 便携版压缩包（不含安装程序）
if ($Zip) {
    $zipPath = Join-Path $OutputDir ("TaskbarTempMonitor_v{0}.zip" -f $version)
    if (Test-Path $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
    $files = Get-ChildItem -LiteralPath $OutputDir -File | Where-Object {
        $_.Extension -ne '.zip' -and $_.Name -notlike '*_Setup*.exe'
    }
    Compress-Archive -Path ($files | ForEach-Object { $_.FullName }) -DestinationPath $zipPath -Force
    Write-Host "Created $zipPath"
}

Write-Host "Built $exe"
Write-Host "Built $uninstaller"
Write-Host "Built $setupExe"
