[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$project = Join-Path $PSScriptRoot 'NodeLayoutHarness\NodeLayoutHarness.csproj'
$output = Join-Path $PSScriptRoot 'NodeLayoutHarness\bin\Release\net8.0-windows'

& dotnet build $project -c Release --nologo --disable-build-servers
if ($LASTEXITCODE) { throw 'Node layout harness build failed' }

Copy-Item (Join-Path $root 'src\startup-hook\bin\Release\net8.0-windows\Gaea3.Localization.StartupHook.dll') `
    (Join-Path $output 'Gaea3.Localization.StartupHook.dll') -Force
Copy-Item (Join-Path $root 'catalog\nodes.zh-CN.json') (Join-Path $output 'nodes.zh-CN.json') -Force

& dotnet run --no-build --project $project -c Release --nologo
if ($LASTEXITCODE) { throw 'Node layout harness failed' }
Write-Host 'PASS: all documented node titles use two-line, non-overflow layout'
