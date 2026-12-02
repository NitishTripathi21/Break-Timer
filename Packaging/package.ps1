<#
.SYNOPSIS
Builds an MSIX package of Break Reminder.

.DESCRIPTION
Produces artifacts\msix\BreakReminder.msix.

For a Store submission, pass the identity values from Partner Center under
Product identity. They must match exactly or the upload is rejected:

    .\package.ps1 -IdentityName 12345Publisher.BreakReminder `
                  -Publisher "CN=ABCD1234-…" `
                  -PublisherDisplayName "NITSYS"

A Store-bound package is left unsigned on purpose: Partner Center signs it with
the Store certificate during ingestion, and a signature of your own would only
be replaced. To install the package on this machine instead, sign it with
-CertificateThumbprint or -SignCertificate; Windows refuses to install an
unsigned MSIX.
#>
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$IdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName,
    [string]$AppDisplayName,
    [string]$PackageVersion = '1.0.1.0',
    [string]$CertificateThumbprint,
    [string]$SignCertificate,
    [string]$SignPassword
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts\msix'
$stage = Join-Path $output 'stage'
$publish = Join-Path $output 'publish'
$package = Join-Path $output 'BreakReminder.msix'
$sourceLogo = Join-Path $root 'src\BreakReminder\Assets\Artwork\Logo.png'

# The SDK is rarely on PATH, so the newest installed copy is located directly.
function Find-SdkTool {
    param([string]$Name)

    $onPath = Get-Command $Name -ErrorAction SilentlyContinue
    if ($onPath) { return $onPath.Source }

    $binRoots = @(
        "${env:ProgramFiles(x86)}\Windows Kits\10\bin",
        "$env:ProgramFiles\Windows Kits\10\bin"
    ) | Where-Object { Test-Path $_ }

    $candidates = foreach ($binRoot in $binRoots) {
        Get-ChildItem $binRoot -Directory -ErrorAction SilentlyContinue |
            Where-Object { $_.Name -match '^10\.' } |
            ForEach-Object { Join-Path $_.FullName "x64\$Name" } |
            Where-Object { Test-Path $_ }
    }

    $best = $candidates | Sort-Object { [version]($_ -replace '.*\\bin\\([0-9.]+)\\.*', '$1') } -Descending | Select-Object -First 1
    if (-not $best) { throw "$Name was not found. Install the Windows SDK." }
    return $best
}

# MSIX wants a tile set, not one image reused at every size. Sizes come from the
# manifest; the targetsize variants are what Windows picks for the taskbar and
# the Start list, where a scaled 150px tile looks soft.
function New-TileAssets {
    param([string]$Source, [string]$Destination)

    Add-Type -AssemblyName System.Drawing
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null

    $tiles = @(
        @{ Name = 'StoreLogo.png';                                   W = 50;  H = 50 }
        @{ Name = 'Square44x44Logo.png';                             W = 44;  H = 44 }
        @{ Name = 'Square44x44Logo.targetsize-16.png';               W = 16;  H = 16 }
        @{ Name = 'Square44x44Logo.targetsize-24.png';               W = 24;  H = 24 }
        @{ Name = 'Square44x44Logo.targetsize-32.png';               W = 32;  H = 32 }
        @{ Name = 'Square44x44Logo.targetsize-48.png';               W = 48;  H = 48 }
        @{ Name = 'Square44x44Logo.targetsize-256.png';              W = 256; H = 256 }
        @{ Name = 'Square44x44Logo.targetsize-24_altform-unplated.png'; W = 24; H = 24 }
        @{ Name = 'Square44x44Logo.targetsize-48_altform-unplated.png'; W = 48; H = 48 }
        @{ Name = 'Square150x150Logo.png';                           W = 150; H = 150 }
        @{ Name = 'Square310x310Logo.png';                           W = 310; H = 310 }
        @{ Name = 'Wide310x150Logo.png';                             W = 310; H = 150 }
    )

    $logo = [System.Drawing.Image]::FromFile($Source)
    try {
        foreach ($tile in $tiles) {
            $bitmap = New-Object System.Drawing.Bitmap($tile.W, $tile.H)
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.Clear([System.Drawing.Color]::Transparent)
                $graphics.InterpolationMode = 'HighQualityBicubic'
                $graphics.PixelOffsetMode = 'HighQuality'
                $graphics.SmoothingMode = 'HighQuality'
                $graphics.CompositingQuality = 'HighQuality'

                # Fitted to the shorter side and centred, which keeps the logo
                # square on the wide tile instead of stretching it.
                $side = [Math]::Min($tile.W, $tile.H)
                $inset = [int]($side * 0.10)
                $drawn = $side - ($inset * 2)
                $x = [int](($tile.W - $drawn) / 2)
                $y = [int](($tile.H - $drawn) / 2)
                $graphics.DrawImage($logo, (New-Object System.Drawing.Rectangle($x, $y, $drawn, $drawn)))
            }
            finally {
                $graphics.Dispose()
            }
            $bitmap.Save((Join-Path $Destination $tile.Name), [System.Drawing.Imaging.ImageFormat]::Png)
            $bitmap.Dispose()
        }
    }
    finally {
        $logo.Dispose()
    }

    Write-Host "Generated $($tiles.Count) tile assets."
}

$makeAppx = Find-SdkTool -Name 'makeappx.exe'
Write-Host "Using $makeAppx"

# Verify generated cleanup targets before removing previous build output.
foreach ($target in @($stage, $publish, $package)) {
    $resolved = [IO.Path]::GetFullPath($target)
    if (-not $resolved.StartsWith([IO.Path]::GetFullPath($output) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Build cleanup target is outside the MSIX output directory."
    }
}
Remove-Item -LiteralPath $stage, $publish, $package -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stage, $publish | Out-Null

dotnet restore (Join-Path $root 'src\BreakReminder\BreakReminder.csproj') --runtime win-x64 --nologo
if ($LASTEXITCODE -ne 0) { throw 'Application restore failed.' }

dotnet publish (Join-Path $root 'src\BreakReminder\BreakReminder.csproj') `
    --configuration $Configuration --runtime win-x64 --self-contained true --output $publish --no-restore
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

Copy-Item (Join-Path $publish '*') $stage -Recurse -Force
New-TileAssets -Source $sourceLogo -Destination (Join-Path $stage 'Assets')

# The manifest in source carries placeholder identity; the real values belong to
# the submission, not the repository.
[xml]$manifest = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml')
if ($IdentityName) { $manifest.Package.Identity.Name = $IdentityName }
if ($Publisher) { $manifest.Package.Identity.Publisher = $Publisher }
if ($PublisherDisplayName) { $manifest.Package.Properties.PublisherDisplayName = $PublisherDisplayName }
if ($AppDisplayName) {
    # Has to match a name reserved for the product, in every place it appears.
    $manifest.Package.Properties.DisplayName = $AppDisplayName
    $manifest.Package.Applications.Application.VisualElements.DisplayName = $AppDisplayName
    $manifest.Package.Applications.Application.VisualElements.DefaultTile.ShortName = $AppDisplayName
}
$manifest.Package.Identity.Version = $PackageVersion
$manifest.Save((Join-Path $stage 'AppxManifest.xml'))

# Checks the values that end up in the package rather than whether a parameter
# was passed, so a wrong default is caught just as readily as a missing one.
# Partner Center reports these one at a time, and each round trip is an upload
# of 75 MB.
$identity = $manifest.Package.Identity
if ($identity.Publisher -notmatch '^CN=[0-9A-Fa-f]{8}-([0-9A-Fa-f]{4}-){3}[0-9A-Fa-f]{12}$') {
    Write-Warning "Identity/Publisher is '$($identity.Publisher)'. The Store expects the publisher ID from Product identity, in the form CN=<guid>, not a company name."
}
if ($identity.Name -notmatch '\.') {
    Write-Warning "Identity/Name is '$($identity.Name)'. Store identity names are normally <publisher>.<product>."
}

Write-Host "Identity: $($identity.Name) / $($identity.Publisher)"
Write-Host "Display name: $($manifest.Package.Properties.DisplayName) (must be a name reserved for the product)"

& $makeAppx pack /d $stage /p $package /o
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx packaging failed.' }

if ($CertificateThumbprint -or $SignCertificate) {
    $signTool = Find-SdkTool -Name 'signtool.exe'
    $arguments = @('sign', '/fd', 'SHA256')
    if ($CertificateThumbprint) { $arguments += @('/sha1', $CertificateThumbprint) }
    else {
        $arguments += @('/f', $SignCertificate)
        if ($SignPassword) { $arguments += @('/p', $SignPassword) }
    }
    $arguments += $package

    & $signTool @arguments
    if ($LASTEXITCODE -ne 0) { throw 'MSIX signing failed.' }
    Write-Host 'Signed. Note that Partner Center replaces this signature during ingestion.'
}

Write-Host "Created $package"
