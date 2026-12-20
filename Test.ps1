param([string]$ExecutablePath)
$ErrorActionPreference = 'Stop'
if (-not $ExecutablePath) {
    & (Join-Path $PSScriptRoot 'Build.ps1') -OutputName 'Backlauncher-test.exe'
    $ExecutablePath = Join-Path $PSScriptRoot 'Backlauncher-test.exe'
}
$ExecutablePath = (Resolve-Path -LiteralPath $ExecutablePath).Path
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('Backlauncher-tests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
Write-Output ('Isolated test data and reports: ' + $testRoot)
foreach ($test in @('game-cache', 'self', 'ui', 'feature', 'launch-options', 'release', 'portable', 'steam-search', 'options-ui', 'resize', 'framing', 'grouping', 'optimization', 'review', 'entry-ui', 'media-options', 'playlist', 'colors', 'font', 'entry-search', 'settings-extras', 'custom-background', 'final-regression', 'interaction', 'refinements', 'window-bounds', 'cover', 'integration')) {
    $folder = Join-Path $testRoot $test
    $process = Start-Process -FilePath $ExecutablePath -ArgumentList @('--' + $test + '-test', ('"' + $folder + '"')) -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0) {
        Get-ChildItem -LiteralPath $folder -Filter '*results.txt' | Get-Content
        throw ($test + ' failed. Reports: ' + $folder)
    }
    Write-Output ($test + ': PASS')
}
Write-Output 'All checks passed. Tests use isolated data and loopback HTTP; external catalogs are not contacted.'
