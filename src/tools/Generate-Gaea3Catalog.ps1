[CmdletBinding()]
param(
    [string]$ExtractedPath = '',
    [string]$OutputPath = '',
    [string]$OverridesPath = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ExtractedPath = if ([string]::IsNullOrWhiteSpace($ExtractedPath)) {
    Join-Path $PSScriptRoot '..\extracted'
} else {
    $ExtractedPath
}
$OutputPath = if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    Join-Path $PSScriptRoot '..\catalog'
} else {
    $OutputPath
}
$extracted = [IO.Path]::GetFullPath($ExtractedPath)
$output = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Path $output -Force | Out-Null
$OverridesPath = if ([string]::IsNullOrWhiteSpace($OverridesPath)) {
    Join-Path $PSScriptRoot 'Overrides.zh-CN.json'
} else {
    $OverridesPath
}
$overrides = Get-Content -LiteralPath $OverridesPath -Raw -Encoding UTF8 | ConvertFrom-Json -AsHashtable

$oldUi = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\..\official-localization-2.3.1\build\ui.zh-CN.json') -Raw -Encoding UTF8 |
    ConvertFrom-Json -AsHashtable
$rows = Get-Content -LiteralPath (Join-Path $extracted 'resources.json') -Raw -Encoding UTF8 |
    ConvertFrom-Json

$exact = @{
    'Network Build' = '网络构建'
    'Batch Build' = '批量构建'
    'Disconnect' = '断开连接'
    'Refresh' = '刷新'
    'Undo' = '撤销'
    'Redo' = '重做'
    'Insert node in connection' = '在连接中插入节点'
    'Load Bake Cache' = '加载烘焙缓存'
    'Select All' = '全选'
    'Export Graph' = '导出节点图'
    'Replace Node' = '替换节点'
    'Export Macro' = '导出宏'
    'Bake Gates' = '烘焙门控'
    'Zoom Selection' = '缩放到所选内容'
    'Add Modifier Menu' = '添加修改器菜单'
    'Multi Mixer' = '多重混合器'
    "What's New" = '更新内容'
    'Copy' = '复制'
    'Paste' = '粘贴'
    'Diagnostics' = '诊断工具'
    'Set Mask Color' = '设置蒙版颜色'
    'Duplicate' = '复制节点'
    'Readouts' = '读数'
    'License Manager' = '许可证管理器'
    'Console' = '控制台'
    'Lock' = '锁定'
    'Viewport' = '视口'
    'Verbose Logging' = '详细日志'
    'Show Statistics' = '显示统计信息'
    'Snap To Items' = '吸附到项目'
    'Nudge Nodes Right' = '向右微移节点'
    'Align Middle' = '垂直居中对齐'
    'Toggle Tile Preview' = '切换分块预览'
    'Paste Properties' = '粘贴属性'
    'New Graph Tab' = '新建节点图标签页'
    'Multi Layers' = '多重图层'
    'Build Export' = '构建并导出'
    'Unbake All' = '取消烘焙全部节点'
    'Group / Ungroup' = '编组/取消编组'
    'Distribute Horizontal' = '水平分布'
    'Reset' = '重置'
    'Save Viewport Screenshot As' = '另存视口截图'
    'Convert Selected Connections To Portals' = '将所选连接转换为门户'
    'Clear Passive Cache' = '清除被动缓存'
    'Gaea2Houdini' = 'Gaea 转 Houdini'
    'Show Node Viewport' = '显示节点视口'
    'Zoom Out' = '缩小'
    'Zoom Extents' = '缩放至全部内容'
    'Align Top' = '顶部对齐'
    'Minimize Window' = '最小化窗口'
    'Save Viewport Screenshot' = '保存视口截图'
    'Cycle Render Intent' = '循环切换渲染意图'
    'Select Descendants' = '选择下游节点'
    'Clear Cache' = '清除缓存'
    'Open Build Folder' = '打开构建文件夹'
    'Options' = '选项'
    'Refresh Selected / All' = '刷新所选/全部'
    'Zoom 100%' = '缩放至 100%'
    'Auto Layout' = '自动布局'
    'Navigate Existing Nodes' = '导航到现有节点'
    'Combine As Layers' = '合并为图层'
    'Save Graph Screenshot As' = '另存节点图截图'
    'Explorer' = '资源浏览器'
    'Lock Preview to Node' = '将预览锁定到节点'
    'Add Note' = '添加注释'
    'Cancel / Reset' = '取消/重置'
    'Start Page' = '开始页'
    'Toolbox' = '工具箱'
    'Copy Nodes' = '复制节点'
    'Reset Layout' = '重置布局'
    'Combine As Inputs' = '合并为输入'
    'Check For Updates' = '检查更新'
    'Set Screenshot Supersample' = '设置截图超采样'
    'Shortcuts' = '快捷键'
    'Mark for Export' = '标记为导出'
    'Set Bake Resolution' = '设置烘焙分辨率'
    'Open Screenshots Folder' = '打开截图文件夹'
    'Multi Combine' = '多重合并'
    'Build Settings' = '构建设置'
    'Terminal' = '终端'
    'Show Grid' = '显示网格'
    'Rename' = '重命名'
    'Delete' = '删除'
    'Open File' = '打开文件'
    'Save File' = '保存文件'
    'Exit' = '退出'
    'Maximize Window' = '最大化窗口'
    'Set UI Scale' = '设置界面缩放'
    'Rebuild All' = '全部重新构建'
    'Start Build' = '开始构建'
    'Open' = '打开'
    'Save' = '保存'
    'Close' = '关闭'
    'Properties' = '属性'
    'Graph' = '节点图'
    'Build' = '构建'
    'Variables' = '变量'
    'About Gaea' = '关于 Gaea'
    'Artifact Explorer' = '成果浏览器'
    'Clean Memory' = '清理内存'
    'Show Locked 2D Viewport' = '显示已锁定的 2D 视口'
    'Show Locked 2D' = '显示已锁定的 2D 视图'
    'Show 2D View' = '显示 2D 视图'
    'Show or hide the grid behind the graph.' = '显示或隐藏节点图背后的网格。'
    'Search for nodes.' = '搜索节点。'
    'Open the global Command Finder to search for and execute any command.' = '打开全局命令查找器，以搜索并执行任意命令。'
    'Show or focus the 2D View panel.' = '显示或聚焦 2D 视图面板。'
    'Show or focus the Assets panel.' = '显示或聚焦资源面板。'
    'Show or hide the Toolbox inside the Graph.' = '显示或隐藏节点图中的工具箱。'
    'Save the current workspace layout.' = '保存当前工作区布局。'
    'Load a saved workspace layout.' = '加载已保存的工作区布局。'
    'Save the current workspace layout as the default.' = '将当前工作区布局保存为默认布局。'
    'Create a new terrain project from a template.' = '从模板创建新的地形项目。'
    'The selected node is marked for build output.' = '将所选节点标记为构建输出。'
    '1024 x 1024' = '1024 x 1024'
    '2048 x 2048' = '2048 x 2048'
    '4096 x 4096' = '4096 x 4096'
    '512 x 512' = '512 x 512'
    '8192 x 8192' = '8192 x 8192'
    '2D View' = '2D 视图'
    'Assets' = '资源'
    'Connections' = '连接'
    'Command Finder' = '命令查找器'
    'Create Group' = '创建组'
    'Delete connection' = '删除连接'
    'Distribute Vertical' = '垂直分布'
    'Gaea' = 'Gaea'
    'Gaea2Unreal' = 'Gaea 转 Unreal'
    'Ignore Underlay' = '忽略底图'
    'Insert Chokepoint' = '插入连接点'
    'Insert chokepoint in connection' = '在连接中插入连接点'
    'Load Layout' = '加载布局'
    'Mutate All' = '全部变异'
    'New from Template' = '从模板新建'
    'Passive Baking When Idle' = '空闲时被动烘焙'
    'Persist Bake Data' = '保留烘焙数据'
    'Portals' = '门户'
    'Quick Navigation' = '快速导航'
    'Record Animation' = '录制动画'
    'Refresh All' = '全部刷新'
    'Select Ancestors' = '选择上游节点'
    'Send Feedback' = '发送反馈'
    'Set Autosave Interval' = '设置自动保存间隔'
    'Show 2D Map' = '显示 2D 地图'
    'Snap To Grid' = '吸附到网格'
    'Stack / Unstack' = '堆叠/取消堆叠'
    'Test Stack/Unstack' = '测试堆叠/取消堆叠'
    'Toggle Data View Collapse' = '切换数据视图折叠'
    'Toggle Engine' = '切换引擎'
    'Toggle Underlay' = '切换底图'
    'Zoom In' = '放大'
    'Align Bottom' = '底部对齐'
    'Align Center' = '居中对齐'
    'Align Right' = '右对齐'
    'Combine As Mixer' = '合并为混合器'
    'Create a new terrain project.' = '创建新的地形项目。'
    'Cut the current selection to the clipboard.' = '将当前选择剪切到剪贴板。'
    'Cut the selected nodes to the clipboard.' = '将所选节点剪切到剪贴板。'
    'Delete existing license' = '删除现有许可证'
    'Enable or disable more detailed diagnostic logging.' = '启用或禁用更详细的诊断日志。'
    'Exit Gaea.' = '退出 Gaea。'
    'Expand or collapse the Data View.' = '展开或折叠数据视图。'
    'Force all nodes to rebuild.' = '强制所有节点重新构建。'
    'Group the selected nodes, or remove them from their current group.' = '将所选节点编组，或将它们从当前组中移除。'
    'Hide performance metrics on nodes.' = '隐藏节点性能指标。'
    'Insert a node into an existing connection.' = '在现有连接中插入节点。'
    'Load a new license, or manage existing license.' = '加载新许可证或管理现有许可证。'
    'Maximize or restore the Gaea window.' = '最大化或还原 Gaea 窗口。'
    'Minimize the Gaea window.' = '最小化 Gaea 窗口。'
    'Paste clipboard contents.' = '粘贴剪贴板内容。'
    'Randomize Seed properties across all applicable nodes to create a new terrain variation.' = '随机化所有适用节点的种子属性，以创建新的地形变化。'
    'Randomize Seed properties on the selected node to create a variation.' = '随机化所选节点的种子属性，以创建变化。'
    'Rebuild all nodes in the graph.' = '重新构建节点图中的所有节点。'
    'Rebuild the selected node to refresh its result.' = '重新构建所选节点以刷新结果。'
    'Redo the most recently undone change.' = '重做最近撤销的更改。'
    'Rename the selected node.' = '重命名所选节点。'
    'Refresh the selected nodes, or all nodes when nothing is selected.' = '刷新所选节点；未选择节点时刷新全部节点。'
    'Remember the current workspace layout when Gaea closes.' = '关闭 Gaea 时记住当前工作区布局。'
    'Remove baking from all baked nodes in the project.' = '移除项目中所有已烘焙节点的烘焙数据。'
    'Remove baking from the selected nodes so they can be recalculated and edited normally.' = '移除所选节点的烘焙数据，使其可以正常重新计算和编辑。'
    'Search for and run Gaea commands from one place.' = '在一个位置搜索并运行 Gaea 命令。'
    'Select all items in the current graph.' = '选择当前节点图中的所有项目。'
    'Select all nodes downstream of the selected node.' = '选择所选节点下游的所有节点。'
    'Select all nodes upstream of the selected node.' = '选择所选节点上游的所有节点。'
    'Show a list of shortcuts.' = '显示快捷键列表。'
    'Show or focus the Connections panel.' = '显示或聚焦连接面板。'
    'Show or focus the Explorer panel.' = '显示或聚焦资源浏览器面板。'
    'Show or focus the Properties panel.' = '显示或聚焦属性面板。'
    'Show or focus the Readouts panel.' = '显示或聚焦读数面板。'
    'Show or focus the Terminal panel.' = '显示或聚焦终端面板。'
    'Show or focus the Toolbox panel.' = '显示或聚焦工具箱面板。'
    'Show or focus the Variables panel.' = '显示或聚焦变量面板。'
    'Show or hide performance metrics on nodes.' = '显示或隐藏节点性能指标。'
    'Show performance metrics on nodes.' = '显示节点性能指标。'
    'Show statistics for the current or most recent build.' = '显示当前构建或最近一次构建的统计信息。'
    'Show the current data as a 2D map.' = '将当前数据显示为 2D 地图。'
    'Show the locked node preview in 2D.' = '在 2D 视图中显示已锁定的节点预览。'
    'Show the selected node in the viewport.' = '在视口中显示所选节点。'
    'Space the selected nodes evenly from left to right.' = '从左到右均匀排列所选节点。'
    'Space the selected nodes evenly from top to bottom.' = '从上到下均匀排列所选节点。'
    'Suspend or resume the Gaea processing engine.' = '暂停或恢复 Gaea 处理引擎。'
    'Toggle tiled preview mode.' = '切换分块预览模式。'
    'Undo the most recent change.' = '撤销最近的更改。'
    'View and customize keyboard shortcuts.' = '查看并自定义键盘快捷键。'
    'View Gaea version, license, and application information.' = '查看 Gaea 版本、许可证和应用程序信息。'
    'Zoom in on the graph.' = '放大节点图。'
    'Zoom out of the graph.' = '缩小节点图。'
    'Zoom the graph to fit the selected nodes.' = '缩放节点图以适合所选节点。'
    'Zoom the graph to show all nodes.' = '缩放节点图以显示所有节点。'
}

$replacements = [ordered]@{
    'Would you like to ' = '是否要'
    'Are you sure you want to ' = '确定要'
    'Please wait' = '请稍候'
    'Please select' = '请选择'
    'Unable to ' = '无法'
    'Failed to ' = '无法'
    'Error' = '错误'
    'Warning' = '警告'
    'Build' = '构建'
    'Export' = '导出'
    'Import' = '导入'
    'Open' = '打开'
    'Save' = '保存'
    'Close' = '关闭'
    'Cancel' = '取消'
    'Reset' = '重置'
    'Selected' = '所选'
    'Node' = '节点'
    'Nodes' = '节点'
    'Graph' = '节点图'
    'Folder' = '文件夹'
    'File' = '文件'
    'Settings' = '设置'
    'Options' = '选项'
    'Memory' = '内存'
    'Cache' = '缓存'
    'Current' = '当前'
    'Default' = '默认'
    'Complete' = '完成'
    'Completed' = '已完成'
    'Progress' = '进度'
    'Resolution' = '分辨率'
    'Screenshot' = '截图'
    'Viewport' = '视口'
    'Preview' = '预览'
    'Color' = '颜色'
    'Heightfield' = '高度场'
    'Mask' = '蒙版'
    'Terrain' = '地形'
    'Project' = '项目'
    'License' = '许可证'
    'Update' = '更新'
    'Updates' = '更新'
    'Restart' = '重启'
    'Continue' = '继续'
    'Try again later' = '请稍后重试'
    'or contact Tech Support' = '或联系技术支持'
    'after build finishes' = '构建完成后'
    'after build' = '构建后'
    'at ' = '以 '
}

function Translate-Value([string]$Source) {
    if ($oldUi.ContainsKey($Source) -and $oldUi[$Source] -is [string] -and $oldUi[$Source].Length -gt 0) {
        $oldTarget = [string]$oldUi[$Source]
        # Do not carry forward partial translations such as "打开 the current window".
        if ($oldTarget -notmatch '(?i)\b(the|and|or|to|of|for|with|from|current|selected|open|save|file|node|nodes|window|panel|settings|license|build|export|import|cache|memory|preview|view|toggle|show|hide|change|reset|restart|failed|error|warning|please|would|want|continue|try|again|later|contact|support)\b') {
            return $oldTarget
        }
    }
    if ($exact.ContainsKey($Source)) {
        return $exact[$Source]
    }

    # Avoid producing grammatically broken mixed-language sentences. Longer
    # descriptions remain English until an explicit translation is available.
    if (($Source -split '\s+').Count -gt 3) {
        return $Source
    }

    $value = $Source
    foreach ($pair in $replacements.GetEnumerator()) {
        $value = $value.Replace($pair.Key, $pair.Value, [StringComparison]::Ordinal)
    }
    if ($value -ne $Source) {
        return $value
    }
    return $Source
}

$catalog = [ordered]@{}
$pending = [Collections.Generic.List[string]]::new()
foreach ($row in $rows | Where-Object { $_.key -and $_.value }) {
    $source = [string]$row.value
    if (!$catalog.Contains($source)) {
        $target = if ($overrides.Messages.ContainsKey([string]$row.key)) {
            [string]$overrides.Messages[[string]$row.key]
        } elseif ($overrides.Statuses.ContainsKey([string]$row.key)) {
            [string]$overrides.Statuses[[string]$row.key]
        } elseif ($overrides.Commands.ContainsKey([string]$row.key)) {
            [string]$overrides.Commands[[string]$row.key]
        } elseif ($overrides.CommandDescriptions.ContainsKey([string]$row.key)) {
            [string]$overrides.CommandDescriptions[[string]$row.key]
        } else {
            Translate-Value $source
        }
        $catalog[$source] = $target
        if ($target -eq $source -and $source -notmatch '^(Gaea|[0-9]+ x [0-9]+)$') {
            $pending.Add($source)
        }
    }
}

# Keep placeholders and line breaks intact so translated dialogs remain safe at runtime.
foreach ($entry in @($catalog.GetEnumerator())) {
    $sourcePlaceholders = [regex]::Matches($entry.Key, '\{[^}]+\}') | ForEach-Object Value
    $targetPlaceholders = [regex]::Matches([string]$entry.Value, '\{[^}]+\}') | ForEach-Object Value
    if ((@($sourcePlaceholders) -join "`0") -ne (@($targetPlaceholders) -join "`0")) {
        $catalog[$entry.Key] = $entry.Key
        if ($entry.Key -notmatch '^(Gaea|[0-9]+ x [0-9]+)$') {
            $pending.Add($entry.Key)
        }
    }
}

$catalog | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $output 'ui.zh-CN.json') -Encoding UTF8
$status = [ordered]@{
    version = '3.0.0.3000'
    sourceCount = $catalog.Count
    translatedCount = @($catalog.GetEnumerator() | Where-Object { $_.Key -ne $_.Value }).Count
    pendingCount = $pending.Count
    pending = @($pending | Sort-Object -Unique)
    source = 'Gaea 3 resources + Gaea 2 dictionary overlap + deterministic machine translation rules'
}
$status | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $output 'translation-status.json') -Encoding UTF8

Write-Host "Catalog entries: $($catalog.Count)"
Write-Host "Translated entries: $($status.translatedCount)"
Write-Host "Pending entries: $($status.pendingCount)"
