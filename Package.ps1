param(
    [string]$ExecutablePath,
    [string]$Destination = (Join-Path $PSScriptRoot 'dist')
)
$ErrorActionPreference = 'Stop'
if (-not $ExecutablePath) {
    & (Join-Path $PSScriptRoot 'Build.ps1') -OutputName 'Backlauncher-release.exe'
    $ExecutablePath = Join-Path $PSScriptRoot 'Backlauncher-release.exe'
}
$ExecutablePath = (Resolve-Path -LiteralPath $ExecutablePath).Path
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$archive = Join-Path (Resolve-Path -LiteralPath $Destination).Path 'Backlauncher-Windows.zip'
$stageRoot = Join-Path ([IO.Path]::GetTempPath()) ('Backlauncher-package-' + [Guid]::NewGuid().ToString('N'))
$stage = Join-Path $stageRoot 'Backlauncher'
$readme = Join-Path $stage 'README.md'
$executable = Join-Path $stage 'Backlauncher.exe'
try {
    New-Item -ItemType Directory -Path $stage | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'README.md') -Destination $readme
    Copy-Item -LiteralPath $ExecutablePath -Destination $executable
    Compress-Archive -LiteralPath $stage -DestinationPath $archive -Force
    Write-Output $archive
} finally {
    foreach ($path in @($readme, $executable, $stage, $stageRoot)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
}
