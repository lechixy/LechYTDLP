# Uploads the debug symbols of the Release packages to Sentry, so crash reports show file names and line numbers.
# Run it after publishing the packages of a release, before the next build replaces the symbols.
# Needs the Sentry CLI (https://cli.sentry.dev) and `sentry auth login`.
param(
    [string[]]$Platforms = @('x64', 'x86', 'ARM64'),
    [string]$Project = 'lech-yt-dlp/lechytdlp'
)
$ErrorActionPreference = 'Stop'

$files = @(foreach ($platform in $Platforms) {
    $rid = "win-$($platform.ToLowerInvariant())"
    # Trimming changes the app, so only the symbols in "linked" match the published one.
    $pdb = Join-Path $PSScriptRoot "..\LechYTDLP\obj\$platform\Release\net8.0-windows10.0.19041.0\$rid\linked\LechYTDLP.pdb"
    if (-not (Test-Path $pdb)) { throw "No symbols for $platform. Publish the Release package first: $pdb" }
    (Resolve-Path $pdb).Path
})

sentry debug-file upload $Project @files
if ($LASTEXITCODE -ne 0) { throw "Upload failed with exit code $LASTEXITCODE" }
