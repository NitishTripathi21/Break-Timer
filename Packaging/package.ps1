param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$CertificateThumbprint
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "artifacts\msix"
$stage = Join-Path $output 'stage'
$publish = Join-Path $output 'publish'
$package = Join-Path $output 'BreakReminder.msix'

$makeAppx = Get-Command makeappx.exe -ErrorAction SilentlyContinue
if (-not $makeAppx) {
    throw 'MakeAppx.exe is required. Install the Windows SDK, then run this script again.'
}

Remove-Item -LiteralPath $stage, $publish, $package -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stage, $publish, (Join-Path $stage 'Assets') | Out-Null

dotnet publish (Join-Path $root 'src\BreakReminder\BreakReminder.csproj') `
    --configuration $Configuration --runtime win-x64 --self-contained true --output $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

Copy-Item (Join-Path $publish '*') $stage -Recurse -Force
Copy-Item (Join-Path $PSScriptRoot 'AppxManifest.xml') (Join-Path $stage 'AppxManifest.xml') -Force
Copy-Item (Join-Path $root 'src\BreakReminder\Assets\Artwork\Logo.png') (Join-Path $stage 'Assets\Logo.png') -Force

& $makeAppx.Source pack /d $stage /p $package /o
if ($LASTEXITCODE -ne 0) { throw 'MakeAppx packaging failed.' }

if ($CertificateThumbprint) {
    $signTool = Get-Command signtool.exe -ErrorAction SilentlyContinue
    if (-not $signTool) { throw 'SignTool.exe is required when CertificateThumbprint is supplied.' }
    & $signTool.Source sign /sha1 $CertificateThumbprint /fd SHA256 $package
    if ($LASTEXITCODE -ne 0) { throw 'MSIX signing failed.' }
}

Write-Host "Created $package"
