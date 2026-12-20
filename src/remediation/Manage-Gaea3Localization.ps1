[CmdletBinding()]
param(
    [ValidateSet('Chinese', 'English', 'Check')]
    [string]$Mode = 'Check',
    [string]$InstallPath = 'C:\Program Files\QuadSpinner\Gaea 3',
    [switch]$NoShellIntegration
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$appRoot = [IO.Path]::GetFullPath($InstallPath).TrimEnd('\')
$packageRoot = $PSScriptRoot
$payload = Join-Path $packageRoot 'payload'
$manifestPath = Join-Path $packageRoot 'files.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json

function Assert-Core {
    foreach ($entry in $manifest.PSObject.Properties) {
        $path = Join-Path $appRoot $entry.Name
        if (!(Test-Path -LiteralPath $path)) {
            throw "文件缺失：$($entry.Name)"
        }

        $actual = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        if (!$actual.Equals([string]$entry.Value, [StringComparison]::OrdinalIgnoreCase)) {
            throw "版本或文件哈希不匹配：$($entry.Name)"
        }
    }
}

function Get-OwnedFiles {
    @(
        'Gaea3.Chinese.exe',
        'Gaea3.Chinese.dll',
        'Gaea3.Chinese.deps.json',
        'Gaea3.Chinese.runtimeconfig.json',
        'Localization/Gaea3.Localization.StartupHook.dll',
        'Localization/Gaea3.Diagnostics.Localization.dll',
        'Localization/ui.zh-CN.json',
        'Localization/nodes.zh-CN.json',
        'Localization/diagnostics.zh-CN.json',
        'Localization/translation-status.json',
        'Localization/package-version.json',
        'Localization/compatibility.json',
        'Localization/help.zh-CN.json',
        'Localization/translation-coverage.json',
        'Localization/Docs.zh-CN/Construction.zh-CN.md',
        'Localization/Docs.zh-CN/PathEditor.zh-CN.md',
        'Localization/Docs.zh-CN/VectorEditor.zh-CN.md',
        'Localization/Docs.zh-CN/guide.zh-CN.html',
        'Localization/Docs.zh-CN/whatsnew.zh-CN.md'
    )
}

function Backup-OwnedFiles([string]$Destination) {
    New-Item -ItemType Directory -Path $Destination -Force | Out-Null
    foreach ($relative in Get-OwnedFiles) {
        $source = Join-Path $appRoot $relative
        if (!(Test-Path -LiteralPath $source)) {
            continue
        }

        $backupFile = Join-Path $Destination $relative
        New-Item -ItemType Directory -Path (Split-Path $backupFile) -Force | Out-Null
        Copy-Item -LiteralPath $source -Destination $backupFile -Force
    }
}

function Remove-OwnedFiles {
    foreach ($relative in Get-OwnedFiles) {
        $path = Join-Path $appRoot $relative
        if (Test-Path -LiteralPath $path -PathType Leaf) {
            Remove-Item -LiteralPath $path -Force
        }
    }
}

function Set-Association([string]$Target) {
    $prog = 'HKCU:\Software\Classes\QuadSpinner.Gaea3'
    New-Item 'HKCU:\Software\Classes\.terrain' -Force | Out-Null
    Set-Item 'HKCU:\Software\Classes\.terrain' -Value 'QuadSpinner.Gaea3'
    New-Item "$prog\shell\open\command" -Force | Out-Null
    Set-Item "$prog\shell\open\command" -Value ('"' + $Target + '" "%1"')
    New-Item "$prog\DefaultIcon" -Force | Out-Null
    Set-Item "$prog\DefaultIcon" -Value ('"' + (Join-Path $appRoot 'Gaea.exe') + '",0')
}

function Save-Link([string]$Path, [string]$Target, [string]$Arguments = '') {
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut($Path)
    $link.TargetPath = $Target
    $link.Arguments = $Arguments
    $link.WorkingDirectory = $appRoot
    $link.IconLocation = (Join-Path $appRoot 'Gaea.exe') + ',0'
    $link.Save()
}

if (!(Test-Path -LiteralPath (Join-Path $appRoot 'Gaea.exe'))) {
    throw '未找到 Gaea 3 安装目录，请使用 -InstallPath 指定目录。'
}

Assert-Core

if ($Mode -eq 'Check') {
    $launcher = Join-Path $appRoot 'Gaea3.Chinese.exe'
    if (!(Test-Path -LiteralPath $launcher)) {
        throw '尚未安装 Gaea 3 中文维护包。'
    }

    foreach ($relative in Get-OwnedFiles) {
        $installed = Join-Path $appRoot $relative
        if (!(Test-Path -LiteralPath $installed -PathType Leaf) -or
            (Get-FileHash -LiteralPath $installed).Hash -ne (Get-FileHash -LiteralPath (Join-Path $payload $relative)).Hash) {
            throw "汉化文件不匹配：$relative"
        }
    }
    $result = Join-Path $packageRoot 'last-check.json'
    [ordered]@{
        mode = $Mode
        compatible = $true
        installPath = $appRoot
        checkedAt = (Get-Date).ToString('o')
    } | ConvertTo-Json | Set-Content -LiteralPath $result -Encoding UTF8
    Write-Host '校验通过：Gaea 3 核心文件和中文维护包均匹配。'
    exit 0
}

$busy = @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
    $_.ProcessName -in @('Gaea', 'Diagnostics', 'Gaea.Swarm', 'Gaea.SwarmHost') -and
    $_.Path -and
    ([IO.Path]::GetDirectoryName($_.Path) -eq $appRoot)
})
if ($busy.Count -gt 0) {
    throw '请先关闭 Gaea 3、诊断工具和仍在运行的构建任务。'
}

$backup = Join-Path $packageRoot ('backups\' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
Backup-OwnedFiles $backup

if ($Mode -eq 'Chinese') {
    foreach ($relative in Get-OwnedFiles) {
        $destination = Join-Path $appRoot $relative
        New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $payload $relative) -Destination $destination -Force
    }

    if ($NoShellIntegration) { return }
    $launcher = Join-Path $appRoot 'Gaea3.Chinese.exe'
    Save-Link (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Gaea 3（中文）.lnk') $launcher
    Save-Link (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3（中文）.lnk') $launcher
    Save-Link (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3（英文恢复）.lnk') $launcher '--english'
    Save-Link (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3 诊断工具（中文）.lnk') $launcher '--diagnostics'
    Save-Link (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Gaea 3 中文帮助.lnk') "$env:WINDIR\explorer.exe" (Join-Path $appRoot 'Localization\Docs.zh-CN\guide.zh-CN.html')
    Save-Link (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3 中文帮助.lnk') "$env:WINDIR\explorer.exe" (Join-Path $appRoot 'Localization\Docs.zh-CN\guide.zh-CN.html')
    Set-Association $launcher
    Write-Host "已安装 Gaea 3 中文维护包。备份：$backup"
}
else {
    Remove-OwnedFiles
    if ($NoShellIntegration) { return }
    foreach ($link in @(
            (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Gaea 3（中文）.lnk'),
            (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Gaea 3 中文帮助.lnk'),
            (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3（中文）.lnk'),
            (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3（英文恢复）.lnk'),
            (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3 诊断工具（中文）.lnk'),
            (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3 中文帮助.lnk')
        )) {
        if (Test-Path -LiteralPath $link) {
            Remove-Item -LiteralPath $link -Force
        }
    }
    $vendor = Join-Path $appRoot 'Gaea.exe'
    Save-Link (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Gaea 3.lnk') $vendor
    Save-Link (Join-Path ([Environment]::GetFolderPath('Programs')) 'Gaea 3.lnk') $vendor
    Set-Association $vendor
    Write-Host "已恢复英文启动。备份：$backup"
}
