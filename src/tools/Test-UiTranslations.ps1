[CmdletBinding()]
param([string]$LocalizationPath)

$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if (!$LocalizationPath) {
    $LocalizationPath = Join-Path $root 'src/startup-hook/bin/Release/net8.0-windows'
    Copy-Item "$root/catalog/*.zh-CN.json" -Destination $LocalizationPath -Force
}
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,UIAutomationClient
$hook = [Reflection.Assembly]::LoadFrom((Resolve-Path "$LocalizationPath/Gaea3.Localization.StartupHook.dll"))
$translate = $hook.GetType('Gaea3Localization').GetMethod('TryTranslate', [Reflection.BindingFlags]'NonPublic,Static')

function Assert-Translation([string]$Source, [string]$Expected) {
    $values = @($Source, '')
    $actual = if ($translate.Invoke($null, $values)) { $values[1] } else { $Source }
    if ($actual.ReplaceLineEndings("`n") -cne $Expected) {
        throw "Translation mismatch: [$Source] -> [$actual], expected [$Expected]"
    }
}

# Test the runtime resolver, including ordering between literal keys and dynamic strings.
$cases = [ordered]@{
    '2D view' = '二维视图'
    'Save image...' = '保存图像…'
    'Measure Tools' = '测量工具'
    'Show Rule/Scale' = '显示标尺与比例尺'
    'Show Measurement Tools' = '显示测量工具'
    'Mask Enhancement' = '蒙版增强'
    'Mask Colors' = '蒙版配色'
    'Hot / FLIR' = '热成像'
    '10 minutes' = '10 分钟'
    '10 Byzantium' = '10 拜占庭'
    '15 minutes' = '15 分钟'
    '15 Iberia' = '15 伊比利亚'
    'Distort' = '扭曲'
    'Combine Blend' = '合并：混合'
    'Gaea 3.0 (3000) Professional' = 'Gaea 3.0 (3000) 专业版'
    'Monitor 3 (Primary)' = '显示器 3（主显示器）'
    'Bake Selected (17 nodes, 3.5 GB)' = '烘焙所选节点（17 个节点，3.5 GB）'
    'WaterDepth (Required)' = '水深（必需）'
    'PNG 16-bit (.png)' = 'PNG 16 位 (.png)'
    'Ctrl + Shift + S' = 'Ctrl + Shift + S'
    'D:\Terrain\ErrorMap.terrain' = 'D:\Terrain\ErrorMap.terrain'
    "Build time:  137 milliseconds`r`nStatus: Is Building" = "构建用时：137 毫秒`n状态：正在构建"
    "Name: TextureBaker`nType: TextureBaker`nState: Error`nBuild Time: 0s`nMesher node must be connected to the Mesher input." =
        "名称：纹理烘焙（TextureBaker）`n类型：纹理烘焙（TextureBaker）`n状态：错误`n构建用时：0 秒`n网格节点必须连接到网格输入端口。"
    "Area: Whole World`r`nFinal size: 2048 x 2048`r`nOutput: Single image`r`nMode: Direct processing" =
        "区域：整个世界`n最终尺寸：2048 x 2048`n输出：单张图像`n模式：直接处理"
    "Name: MyTerrain`r`nType: Combine`r`nState: Error`r`nBuild Time: 0s`r`nThe port In is required and is not connected.`r`nThe port Input2 is required and is not connected." =
        "名称：MyTerrain`n类型：合并（Combine）`n状态：错误`n构建用时：0 秒`n必需端口`“输入`”尚未连接。`n必需端口`“输入 2`”尚未连接。"
}
foreach ($case in $cases.GetEnumerator()) { Assert-Translation $case.Key $case.Value }
Write-Host "PASS: $($cases.Count) UI translation cases"
