[CmdletBinding()]
param(
    [string]$InstallPath = 'C:\Program Files\QuadSpinner\Gaea 3',
    [string]$OutputPath = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$install = [IO.Path]::GetFullPath($InstallPath).TrimEnd('\')
$OutputPath = if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    Join-Path $PSScriptRoot '..\extracted'
} else {
    $OutputPath
}
$output = [IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Path $output -Force | Out-Null

function Get-Sha256([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToUpperInvariant()
}

function Escape-Tsv([string]$Value) {
    $Value.Replace('\', '\\').Replace("`t", '\t').Replace("`r", '\r').Replace("`n", '\n')
}

$assemblies = @(
    'Gaea.exe',
    'Gaea.dll',
    'Gaea.Engine.dll',
    'Gaea.Nodes.dll',
    'Gaea.runtimeconfig.json',
    'Diagnostics.exe',
    'Diagnostics.dll',
    'Diagnostics.runtimeconfig.json'
)
$manifest = [ordered]@{
    version = (Get-Item (Join-Path $install 'Gaea.exe')).VersionInfo.FileVersion
    installPath = $install
    files = [ordered]@{}
    resources = @()
}

foreach ($name in $assemblies) {
    $path = Join-Path $install $name
    if (Test-Path -LiteralPath $path) {
        $manifest.files[$name] = [ordered]@{
            sha256 = Get-Sha256 $path
            length = (Get-Item -LiteralPath $path).Length
        }
    }
}

$resourceRows = [Collections.Generic.List[object]]::new()
foreach ($name in @('Gaea.dll', 'Gaea.Engine.dll', 'Gaea.Nodes.dll')) {
    $path = Join-Path $install $name
    if (!(Test-Path -LiteralPath $path)) {
        continue
    }

    $assembly = [Reflection.Assembly]::LoadFile($path)
    foreach ($resourceName in $assembly.GetManifestResourceNames() |
        Where-Object { $_.EndsWith('.resources', [StringComparison]::Ordinal) } |
        Sort-Object) {
        $baseName = $resourceName.Substring(0, $resourceName.Length - '.resources'.Length)
        try {
            $manager = [Resources.ResourceManager]::new($baseName, $assembly)
            $set = $manager.GetResourceSet([Globalization.CultureInfo]::InvariantCulture, $true, $false)
            if ($null -eq $set) {
                $resourceRows.Add([ordered]@{
                    assembly = $name
                    resource = $resourceName
                    key = $null
                    value = $null
                    error = 'EMPTY'
                })
                continue
            }

            foreach ($item in $set) {
                $entry = [Collections.DictionaryEntry]$item
                $resourceRows.Add([ordered]@{
                    assembly = $name
                    resource = $resourceName
                    key = [string]$entry.Key
                    value = [string]$entry.Value
                    error = $null
                })
            }
        }
        catch {
            $resourceRows.Add([ordered]@{
                assembly = $name
                resource = $resourceName
                key = $null
                value = $null
                error = $_.Exception.Message
            })
        }
    }
}

$manifest.resources = @($resourceRows |
    Select-Object assembly, resource -Unique |
    ForEach-Object {
        $assemblyName = $_.assembly
        $resourceName = $_.resource
        $group = @($resourceRows | Where-Object {
            $_.assembly -eq $assemblyName -and $_.resource -eq $resourceName
        })
        [ordered]@{
            assembly = $assemblyName
            resource = $resourceName
            count = @($group | Where-Object { $null -ne $_.key }).Count
            errors = @($group | Where-Object { $null -ne $_.error } | Select-Object -ExpandProperty error -Unique)
        }
    })

$manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $output 'manifest.json') -Encoding UTF8
$resourceRows | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $output 'resources.json') -Encoding UTF8

$tsv = $resourceRows |
    Where-Object { $null -ne $_.key } |
    Sort-Object assembly, resource, key |
    ForEach-Object {
        '{0}`t{1}`t{2}`t{3}' -f
            $_.assembly,
            $_.resource,
            (Escape-Tsv $_.key),
            (Escape-Tsv $_.value)
    }
Set-Content -LiteralPath (Join-Path $output 'resources.tsv') -Value $tsv -Encoding UTF8

Write-Host "Extracted $(@($resourceRows | Where-Object { $null -ne $_.key }).Count) resource entries."
Write-Host "Output: $output"
