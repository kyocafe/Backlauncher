param([string]$OutputName = 'Backlauncher.exe')
$ErrorActionPreference = 'Stop'
$frameworkPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path (Join-Path $frameworkPath 'csc.exe'))) {
    $frameworkPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compilerPath = Join-Path $frameworkPath 'csc.exe'
$compileArgs = @(
    '/nologo', '/target:winexe', '/optimize+',
    ('/resource:' + (Join-Path $PSScriptRoot 'Repository.txt') + ',Backlauncher.Repository'),
    ('/win32icon:' + (Join-Path $PSScriptRoot 'icon.ico')),
    ('/resource:' + (Join-Path $PSScriptRoot 'icon.ico') + ',Backlauncher.Icon'),
    ('/out:' + (Join-Path $PSScriptRoot $OutputName)),
    ('/reference:' + (Join-Path $frameworkPath 'WPF\PresentationFramework.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'WPF\PresentationCore.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'WPF\WindowsBase.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'System.Xaml.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'System.Net.Http.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'System.Web.Extensions.dll')),
    (Join-Path $PSScriptRoot 'Backlauncher.cs'),
    (Join-Path $PSScriptRoot 'CoverPicker.cs'),
    (Join-Path $PSScriptRoot 'CoverFraming.cs'),
    (Join-Path $PSScriptRoot 'FeatureTests.cs'),
    (Join-Path $PSScriptRoot 'GroupingTests.cs'),
    (Join-Path $PSScriptRoot 'OptimizationTests.cs'),
    (Join-Path $PSScriptRoot 'ReviewTests.cs'),
    (Join-Path $PSScriptRoot 'FinalRegressionTests.cs'),
    (Join-Path $PSScriptRoot 'GroupFlowPanel.cs'),
    (Join-Path $PSScriptRoot 'OptionsFeatures.cs'),
    (Join-Path $PSScriptRoot 'LibraryTools.cs'),
    (Join-Path $PSScriptRoot 'GameCovers.cs'),
    (Join-Path $PSScriptRoot 'GameCacheTests.cs'),
    (Join-Path $PSScriptRoot 'PortableData.cs'),
    (Join-Path $PSScriptRoot 'SteamSearch.cs'),
    (Join-Path $PSScriptRoot 'Playlist.cs'),
    (Join-Path $PSScriptRoot 'Colors.cs'),
    (Join-Path $PSScriptRoot 'Fonts.cs'),
    (Join-Path $PSScriptRoot 'SettingsExtras.cs'),
    (Join-Path $PSScriptRoot 'InteractionFeatures.cs'),
    (Join-Path $PSScriptRoot 'CatalogRefinements.cs'),
    (Join-Path $PSScriptRoot 'RefinementsTests.cs'),
    (Join-Path $PSScriptRoot 'CustomBackground.cs'),
    (Join-Path $PSScriptRoot 'EntrySearch.cs'),
    ('/reference:' + (Join-Path $frameworkPath 'System.Windows.Forms.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'System.Drawing.dll')),
    (Join-Path $PSScriptRoot 'PlaylistTests.cs'),
    (Join-Path $PSScriptRoot 'WindowBounds.cs'),
    ('/reference:' + (Join-Path $frameworkPath 'System.IO.Compression.dll')),
    ('/reference:' + (Join-Path $frameworkPath 'System.dll'))
)
& $compilerPath @compileArgs
if ($LASTEXITCODE -ne 0) { throw 'Could not build Backlauncher.' }
Write-Output ($OutputName + ' built successfully.')
