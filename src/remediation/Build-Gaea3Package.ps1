[CmdletBinding()]
param(
    [string]$Root = '',
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$LocalizationVersion = '1.1.11',
    [ValidatePattern('^\d+\.\d+\.\d+\.\d+$')]
    [string]$GaeaVersion = '3.0.0.3000',
    [switch]$Build
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($Root)) {
    $Root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
}
$Root = [IO.Path]::GetFullPath($Root)
$catalog = Join-Path $Root 'catalog'
& (Join-Path $Root 'src\tools\Test-NodeNames.ps1')
$packageBase = "Gaea-$GaeaVersion-简体中文维护包-v$LocalizationVersion"
$artifacts = Join-Path $Root 'artifacts'
$package = [IO.Path]::GetFullPath((Join-Path $artifacts $packageBase))
$payload = [IO.Path]::GetFullPath((Join-Path $package 'payload'))
$localization = [IO.Path]::GetFullPath((Join-Path $payload 'Localization'))
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
New-Item -ItemType Directory -Path $localization -Force | Out-Null

if ($Build) {
    & dotnet build (Join-Path $Root 'src\startup-hook\Gaea3.Localization.StartupHook.csproj') -c Release --nologo --disable-build-servers
    if ($LASTEXITCODE) { throw 'StartupHook build failed' }
    & dotnet build (Join-Path $Root 'src\diagnostics\Gaea3.Diagnostics.Localization.csproj') -c Release --nologo --disable-build-servers
    if ($LASTEXITCODE) { throw 'Diagnostics build failed' }
    & dotnet build (Join-Path $Root 'src\launcher\Gaea3.Chinese.csproj') -c Release --nologo --disable-build-servers
    if ($LASTEXITCODE) { throw 'Launcher build failed' }
}

Copy-Item (Join-Path $Root 'src\startup-hook\bin\Release\net8.0-windows\Gaea3.Localization.StartupHook.dll') $localization -Force
Copy-Item (Join-Path $Root 'src\diagnostics\bin\Release\net8.0-windows\Gaea3.Diagnostics.Localization.dll') $localization -Force
foreach ($file in Get-ChildItem (Join-Path $Root 'src\launcher\bin\Release\net8.0-windows') -File) {
    if ($file.Extension -ne '.pdb') {
        Copy-Item $file.FullName $payload -Force
    }
}
Copy-Item (Join-Path $catalog 'ui.zh-CN.json') $localization -Force
Copy-Item (Join-Path $catalog 'nodes.zh-CN.json') $localization -Force
Copy-Item (Join-Path $catalog 'help.zh-CN.json') $localization -Force
Copy-Item (Join-Path $catalog 'translation-coverage.json') $localization -Force
$status = Get-Content (Join-Path $catalog 'translation-status.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$translationGeneratedAt = if ($status.PSObject.Properties.Name -contains 'generatedAt') {
    [string]$status.generatedAt
}
else {
    (Get-Item (Join-Path $catalog 'translation-status.json')).LastWriteTimeUtc.ToString('o')
}
$statusOutput = [ordered]@{}
foreach ($property in $status.PSObject.Properties) {
    $statusOutput[$property.Name] = $property.Value
}
$statusOutput.packageVersion = $LocalizationVersion
$statusOutput.gaeaVersion = $GaeaVersion
$statusOutput.language = 'zh-CN'
$statusOutput.buildType = 'community-localization'
$statusOutput.translationGeneratedAt = $translationGeneratedAt
$statusOutput.packageGeneratedAt = (Get-Date).ToUniversalTime().ToString('o')
$statusOutput | ConvertTo-Json -Depth 12 | Set-Content (Join-Path $localization 'translation-status.json') -Encoding UTF8
$packageInfo = [ordered]@{
    packageVersion = $LocalizationVersion
    gaeaVersion = $GaeaVersion
    language = 'zh-CN'
    buildType = 'community-localization'
    translationGeneratedAt = $translationGeneratedAt
    packageGeneratedAt = (Get-Date).ToUniversalTime().ToString('o')
}
$packageInfo | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $localization 'package-version.json') -Encoding UTF8
$docs = Join-Path $localization 'Docs.zh-CN'
New-Item -ItemType Directory -Path $docs -Force | Out-Null
foreach ($file in Get-ChildItem (Join-Path $Root 'docs\help') -File) {
    Copy-Item $file.FullName $docs -Force
}

$coveragePath = Join-Path $catalog 'translation-coverage.json'
$coverage = Get-Content $coveragePath -Raw -Encoding UTF8 | ConvertFrom-Json
if ([int]$coverage.ordinaryEnglishUnresolvedCount -gt 0) {
    throw "存在普通英文未翻译项：$($coverage.ordinaryEnglishUnresolvedCount)"
}

$diagnostics = [ordered]@{}
$diagnosticsCatalog = Get-Content (Join-Path $catalog 'diagnostics.zh-CN.json') -Raw -Encoding UTF8 |
    ConvertFrom-Json
if ($diagnosticsCatalog -is [array]) {
    foreach ($entry in $diagnosticsCatalog) {
        if ($entry.Source -and $entry.Target) {
            $diagnostics[[string]$entry.Source] = [string]$entry.Target
        }
    }
}
else {
    foreach ($property in $diagnosticsCatalog.PSObject.Properties) {
        $diagnostics[[string]$property.Name] = [string]$property.Value
    }
}
$diagnostics | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $localization 'diagnostics.zh-CN.json') -Encoding UTF8

$sourceManifest = Get-Content (Join-Path $Root 'src\extracted\manifest.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$compatibility = [ordered]@{}
foreach ($entry in $sourceManifest.files.PSObject.Properties) {
    $compatibility[$entry.Name] = $entry.Value.sha256
}
foreach ($file in Get-ChildItem $payload -File -Recurse) {
    $relative = $file.FullName.Substring($payload.Length).TrimStart('\').Replace('\', '/')
    if ($relative -ne 'Localization/compatibility.json') {
        $compatibility[$relative] = (Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToUpperInvariant()
    }
}
$compatibilityPath = Join-Path $localization 'compatibility.json'
$compatibility | ConvertTo-Json -Depth 4 | Set-Content $compatibilityPath -Encoding UTF8

$files = [ordered]@{}
foreach ($entry in $sourceManifest.files.PSObject.Properties) {
    $files[$entry.Name] = $entry.Value.sha256
}
$files | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $package 'files.json') -Encoding UTF8

$usage = @"
# Gaea 3 简体中文维护包 v$LocalizationVersion（非官方）

本包仅提供 Gaea $GaeaVersion 的中文界面映射和启动器，不包含 Gaea 原版程序、许可证或破解内容。

包版本：v$LocalizationVersion  
Gaea 原版版本：$GaeaVersion

## 使用

1. 关闭 Gaea 3。
2. 以管理员身份运行 安装或修复中文.cmd。
3. 使用桌面或开始菜单中的 Gaea 3（中文）启动。
4. 如需恢复英文，运行 恢复英文.cmd。
5. 中文帮助文件位于 Gaea 安装目录的 Localization\Docs.zh-CN。
6. 原生 Resources\Documentation\guide.html 始终保持不变；请使用“Gaea 3 中文帮助”快捷方式打开中文帮助。

## 双语节点

节点以“中文（英文原名）”显示，长名称会自动换行。在节点图按 Tab，输入“侵蚀”或“ero”即可搜索。已自定义的节点名保持原样。

## 迁移与保存

打开旧版本的地形后，可在“项目 → 显示迁移报告”中查看变更。输入“合并”或“Combine”都可以查找合并节点；常见端口说明已翻译，仍可按英文搜索。数字编号和 JSON 保留原文。

如果属性栏提示节点不在锁定节点的下游，当前预览不会显示这里的更改。可先解除预览锁定再查看。关闭有更改的地形时，选择“保存”“不保存”或“取消”。

## 兼容性

本包严格锁定 Gaea $GaeaVersion。官方更新后若版本或文件哈希不匹配，启动器会拒绝加载汉化并提示使用英文。

后续仅更新翻译内容时，会递增汉化包版本号（例如 v1.0.1、v1.1.0）；Gaea 原版版本号保持单独记录。

## 声明

本项目是社区制作的非官方本地化补充，与 QuadSpinner 无隶属关系。使用者必须自行拥有合法的 Gaea 安装。
"@
$usage | Set-Content (Join-Path $package '使用说明.md') -Encoding UTF8

$notice = @"
# NOTICE

本包是 Gaea $GaeaVersion、汉化包 v$LocalizationVersion 的非官方简体中文维护包，仅用于中文本地化。

- 不包含 Gaea 原版程序、许可证或破解内容。
- 界面与文档翻译以机器翻译为主，并复用既有中文术语。
- 品牌名、节点 ID、文件路径、扩展名、API 名称和错误代码可能保留英文。
- 中文文档仅供参考；涉及许可证、法律和技术支持时，以原版英文内容为准。
- 本包与 QuadSpinner 无隶属关系。
"@
$notice | Set-Content (Join-Path $package 'NOTICE.md') -Encoding UTF8

foreach ($item in @(
        @{ Name = '安装或修复中文.cmd'; Mode = 'Chinese' },
        @{ Name = '检查安装.cmd'; Mode = 'Check' },
        @{ Name = '恢复英文.cmd'; Mode = 'English' }
    )) {
    $launcherScript = @"
@echo off
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Manage-Gaea3Localization.ps1" -Mode $($item.Mode)
pause
"@
    $launcherScript | Set-Content (Join-Path $package $item.Name) -Encoding ASCII
}
Copy-Item (Join-Path $PSScriptRoot 'Manage-Gaea3Localization.ps1') (Join-Path $package 'Manage-Gaea3Localization.ps1') -Force
Copy-Item (Join-Path $Root 'LICENSE') $package -Force

$zip = Join-Path $artifacts "Gaea-$GaeaVersion-zh-CN-v$LocalizationVersion.zip"
if (Test-Path -LiteralPath $zip) {
    Remove-Item -LiteralPath $zip -Force
}
$releaseFiles = @('payload', '安装或修复中文.cmd', '恢复英文.cmd', '检查安装.cmd', '使用说明.md',
    'files.json', 'Manage-Gaea3Localization.ps1', 'NOTICE.md', 'LICENSE') | ForEach-Object { Join-Path $package $_ }
Compress-Archive -LiteralPath $releaseFiles -DestinationPath $zip -CompressionLevel Optimal
Write-Host "Package: $package"
Write-Host "Zip: $zip"
