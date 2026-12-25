<#
Prepares the files for the experimental PO token option in LechYTDLP/Tools/x64/pot/.

Downloads bgutil-ytdlp-pot-provider (GPL-3.0) from GitHub, installs its production npm packages with
LechYTDLP/Tools/x64/deno.exe and copies the result. The canvas package runs its install script, which
downloads a prebuilt Windows x64 library. It has no ARM64 build, so only the x64 package gets this option.
#>
param([string]$Version = '2.0.2')

$ErrorActionPreference = 'Stop'
$tools = Join-Path $PSScriptRoot '..\LechYTDLP\Tools\x64' | Resolve-Path
$deno = Join-Path $tools 'deno.exe'
$target = Join-Path $tools 'pot'
if (-not (Test-Path $deno)) { throw "$deno is missing. See CONTRIBUTING.md." }

$work = Join-Path ([IO.Path]::GetTempPath()) "pot-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $work | Out-Null
try {
    $repo = 'https://github.com/Brainicism/bgutil-ytdlp-pot-provider'
    Invoke-WebRequest "$repo/archive/refs/tags/$Version.zip" -OutFile "$work\source.zip" -UseBasicParsing
    Invoke-WebRequest "$repo/releases/download/$Version/bgutil-ytdlp-pot-provider.zip" -OutFile "$work\plugin.zip" -UseBasicParsing
    Expand-Archive "$work\source.zip" "$work\source"
    $source = "$work\source\bgutil-ytdlp-pot-provider-$Version"
    $server = "$source\server"

    # Development packages would triple the size. The lock file still pins every version.
    $package = Get-Content "$server\package.json" -Raw | ConvertFrom-Json
    $package.PSObject.Properties.Remove('devDependencies')
    $package.PSObject.Properties.Remove('allowScripts')
    [IO.File]::WriteAllText("$server\package.json", ($package | ConvertTo-Json -Depth 10))

    Push-Location $server
    try {
        $env:DENO_DIR = "$work\cache"
        # Hoisted packages are real files. The default layout uses links, which an MSIX package can't contain.
        & $deno install --allow-scripts=npm:canvas --node-modules-linker=hoisted
        if ($LASTEXITCODE -ne 0) { throw "deno install failed with exit code $LASTEXITCODE." }
    }
    finally { Pop-Location; Remove-Item Env:DENO_DIR }

    Remove-Item "$server\node_modules\.deno", "$server\node_modules\.bin" -Recurse -Force -ErrorAction SilentlyContinue
    Get-ChildItem "$server\node_modules" -Recurse -File -Include '*.d.ts', '*.d.mts', '*.d.cts', '*.map' | Remove-Item -Force

    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    New-Item -ItemType Directory "$target\server", "$target\plugins\bgutil" | Out-Null
    Copy-Item "$server\src", "$server\node_modules", "$server\package.json" "$target\server" -Recurse
    Copy-Item "$source\LICENSE" "$target\LICENSE"
    Expand-Archive "$work\plugin.zip" "$target\plugins\bgutil"
    "Ready: $target"
}
finally { Remove-Item $work -Recurse -Force }
