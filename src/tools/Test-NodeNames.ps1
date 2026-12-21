$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$catalog = Get-Content -LiteralPath "$root/catalog/nodes.zh-CN.json" -Raw -Encoding UTF8 | ConvertFrom-Json
$entries = @($catalog.Nodes.PSObject.Properties)
if ($entries.Count -ne 176 -or $entries.Count -ne $catalog.DocumentedNodeCount) {
    throw "Unexpected node count for build 3000: $($entries.Count)"
}
foreach ($entry in $entries) {
    $id = $entry.Name
    $label = $entry.Value.DisplayName
    $pattern = '^[^（）\r\n]*[\u3400-\u9fff][^（）\r\n]*（' + [regex]::Escape($id) + '）$'
    if ($label -cnotmatch $pattern) { throw "Invalid node label: $id -> $label" }
}
$guide = Get-Content -LiteralPath "$root/docs/help/guide.zh-CN.html" -Raw -Encoding UTF8
$titles = [regex]::Matches($guide, '(?<zh>[^<>]+)<small class="node-id">（(?<id>\w+)）</small>')
if ($titles.Count -ne 78) { throw "Unexpected bilingual title count: $($titles.Count)" }
foreach ($title in $titles) {
    $id = $title.Groups['id'].Value
    if ($catalog.Nodes.$id.DisplayName -cne ($title.Groups['zh'].Value + "（$id）")) {
        throw "Guide and catalog disagree: $id"
    }
}
Write-Host "PASS: $($entries.Count) node labels, $($titles.Count) guide titles"
