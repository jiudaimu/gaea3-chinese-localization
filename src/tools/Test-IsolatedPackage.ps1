Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$gaeaVersion = '3.0.0.3000'
$localizationVersion = '1.1.11'
$packagePattern = "Gaea-$gaeaVersion-*-v$localizationVersion.zip"
$workspace = (Resolve-Path "$PSScriptRoot\..\..").Path
$stage = Join-Path $workspace ('.tmp-zh-test-' + [Guid]::NewGuid().ToString('N'))
$app = Join-Path $stage 'app'
$kit = Join-Path $stage 'package'
$source = Join-Path $workspace '.tmp-gaea3-ui-fixture'
$zip = (Get-ChildItem -LiteralPath "$workspace\artifacts" -File -Filter $packagePattern |
    Select-Object -First 1).FullName
if ([string]::IsNullOrWhiteSpace($zip)) { throw "Package archive not found: $packagePattern" }
$packageBase = [IO.Path]::GetFileNameWithoutExtension($zip)
Expand-Archive -LiteralPath $zip -DestinationPath $kit
if ((Test-Path "$kit\backups") -or (Test-Path "$kit\last-check.json")) { throw 'Private files in archive' }
$packageInfo = Get-Content "$kit\payload\Localization\package-version.json" -Raw -Encoding UTF8 | ConvertFrom-Json
if ($packageInfo.packageVersion -ne $localizationVersion -or
    $packageInfo.gaeaVersion -ne $gaeaVersion -or
    $packageInfo.language -ne 'zh-CN' -or
    $packageInfo.buildType -ne 'community-localization') {
    throw 'Package version metadata mismatch'
}
New-Item -ItemType Directory -Path "$app\Resources\Documentation" -Force | Out-Null
foreach ($key in (Get-Content "$kit\files.json" -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties.Name) {
    Copy-Item -LiteralPath (Join-Path $source $key) -Destination $app
}
$guide = "$app\Resources\Documentation\guide.html"
$fixtureEnglishGuide = Join-Path $source 'Localization\guide.original.3000.html'
if (!(Test-Path -LiteralPath $fixtureEnglishGuide)) {
    throw 'Isolated fixture is missing the original English guide.'
}
Copy-Item -LiteralPath $fixtureEnglishGuide -Destination $guide
$hash = (Get-FileHash $guide).Hash
function Test-Mode($mode, $success = $true) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$kit\Manage-Gaea3Localization.ps1" -Mode $mode -InstallPath $app -NoShellIntegration
    if (($LASTEXITCODE -eq 0) -ne $success) { throw "Unexpected installer result: $mode / $LASTEXITCODE" }
}
function Test-Launcher($expected) {
    $result = Join-Path $stage "verify-$expected.json"
    $process = Start-Process "$app\Gaea3.Chinese.exe" -WindowStyle Hidden -ArgumentList "--verify-localization `"$result`"" -PassThru -Wait
    $report = Get-Content -LiteralPath $result -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($report.compatible -ne $expected -or ($process.ExitCode -eq 0) -ne $expected) { throw 'Unexpected launcher compatibility' }
    if (!$expected -and ($report.errors -notmatch 'ui.zh-CN.json').Count) { throw 'Wrong rejection reason' }
}
Test-Mode Chinese
Test-Mode Check
Test-Launcher $true
if ((Get-FileHash $guide).Hash -ne $hash) { throw 'Native guide.html was modified' }
if (!(Test-Path "$app\Localization\Docs.zh-CN\guide.zh-CN.html")) { throw 'Localized guide was not installed externally' }
Add-Content -LiteralPath "$app\Localization\ui.zh-CN.json" -Value ' '
Test-Launcher $false
Test-Mode Chinese
Test-Mode Check
Test-Mode English
if ((Get-FileHash $guide).Hash -ne $hash -or (Test-Path "$app\Gaea3.Chinese.exe")) { throw 'Rollback failed' }
[ordered]@{
    zip = (Get-FileHash $zip).Hash
    packageVersion = $localizationVersion
    gaeaVersion = $gaeaVersion
    packageName = $packageBase
    checkedAt = (Get-Date).ToString('o')
    originalGuide = $hash
    passed = @('archive-privacy','install','check','launcher','reject-modified-ui','repair','english-restore')
} | ConvertTo-Json | Set-Content "$workspace\ui-test-receipts\package-test.json" -Encoding UTF8
Write-Host 'PASS: install, check, launcher, tamper rejection, repair, rollback'
