param(
    [string]$Configuration = 'Release',
    [string]$SignCertificate,
    [string]$SignPassword
)

$ErrorActionPreference = 'Stop'

# Signing needs SignTool from the Windows SDK. The build stays usable without
# it, so an unsigned installer remains the default rather than a hard failure.
function Invoke-Signing {
    param([string]$Path)

    if (-not $SignCertificate) { return }
    if (-not (Test-Path -LiteralPath $SignCertificate)) { throw "Signing certificate not found: $SignCertificate" }

    # A timestamp keeps the signature valid after the certificate expires.
    $timestamp = 'http://timestamp.digicert.com'
    $signTool = Get-Command signtool.exe -ErrorAction SilentlyContinue

    if ($signTool) {
        $arguments = @('sign', '/fd', 'SHA256', '/f', $SignCertificate)
        if ($SignPassword) { $arguments += @('/p', $SignPassword) }
        $arguments += @('/tr', $timestamp, '/td', 'SHA256', $Path)

        & $signTool.Source @arguments
        if ($LASTEXITCODE -ne 0) { throw "Signing failed for $Path" }
        return
    }

    # No Windows SDK on this machine. PowerShell can sign on its own, which
    # keeps the build working on a plain developer box.
    $secure = if ($SignPassword) { ConvertTo-SecureString -String $SignPassword -Force -AsPlainText } else { $null }
    $certificate = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2 @(
        (Resolve-Path -LiteralPath $SignCertificate).Path
        $secure
        'Exportable'
    )

    $result = Set-AuthenticodeSignature -FilePath $Path -Certificate $certificate -HashAlgorithm SHA256 -TimestampServer $timestamp

    # A self-signed certificate reports UnknownError because its root is not in
    # the machine's trust store. The file is still signed, so that is a warning
    # rather than a build failure; anything else means the signature is missing.
    if ($result.Status -eq 'UnknownError' -and $result.SignerCertificate) {
        Write-Warning "Signed, but the certificate chain is not trusted on this machine. Expected for a self-signed certificate; see Signing\README.md."
        return
    }

    if ($result.Status -ne 'Valid') { throw "Signing failed for $Path : $($result.StatusMessage)" }
}
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root 'artifacts\publish'
$publishForInstaller = Join-Path $root 'artifacts\publish-current'
$stage = Join-Path $root 'artifacts\iexpress-stage'
$output = Join-Path $root 'artifacts\installer'
$installerBuild = Join-Path $root 'artifacts\installer-build'
$payload = Join-Path $stage 'BreakReminderPayload.zip'
$target = Join-Path $output 'BreakReminderSetup.exe'
$installerProject = Join-Path $PSScriptRoot 'Installer\BreakReminderInstaller.csproj'

Remove-Item -LiteralPath $publishForInstaller -Recurse -Force -ErrorAction SilentlyContinue

# The publish below runs with --no-restore, so the assets file has to carry the
# win-x64 target already. A plain dotnet build or test writes one without it,
# which fails the publish with NETSDK1047.
dotnet restore (Join-Path $root 'src\BreakReminder\BreakReminder.csproj') --runtime win-x64 --nologo
if ($LASTEXITCODE -ne 0) { throw 'Application restore failed.' }

dotnet publish (Join-Path $root 'src\BreakReminder\BreakReminder.csproj') --configuration $Configuration --runtime win-x64 --self-contained true --output $publishForInstaller --no-restore
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

if (Test-Path -LiteralPath $publish) {
    foreach ($existingFile in Get-ChildItem -LiteralPath $publish -File -Recurse) {
        try {
            $lockProbe = [System.IO.File]::Open($existingFile.FullName, [System.IO.FileMode]::Open, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
            $lockProbe.Dispose()
        }
        catch {
            throw "The publish folder is in use by another process: $($existingFile.FullName). Close Break Reminder and rerun the build."
        }
    }
}

Remove-Item -LiteralPath $publish -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $publish | Out-Null
Copy-Item -Path (Join-Path $publishForInstaller '*') -Destination $publish -Recurse -Force

$currentExeHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $publishForInstaller 'BreakReminder.exe')).Hash
$mirrorExeHash = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $publish 'BreakReminder.exe')).Hash
if ($currentExeHash -ne $mirrorExeHash) { throw 'The publish mirror verification failed: BreakReminder.exe hashes differ.' }

Remove-Item -LiteralPath $stage, $output, $installerBuild -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stage, $output, $installerBuild | Out-Null
Compress-Archive -Path (Join-Path $publishForInstaller '*') -DestinationPath $payload -CompressionLevel Optimal
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-BreakReminder.ps1'), (Join-Path $PSScriptRoot 'Uninstall-BreakReminder.ps1') -Destination $stage -Force

dotnet restore $installerProject --nologo
if ($LASTEXITCODE -ne 0) { throw 'Installer project restore failed.' }

dotnet publish $installerProject --configuration $Configuration --runtime win-x64 --self-contained true --output $installerBuild --no-restore --nologo
if ($LASTEXITCODE -ne 0) { throw 'Installer project publish failed.' }

$builtInstaller = Join-Path $installerBuild 'BreakReminderSetup.exe'
if (-not (Test-Path -LiteralPath $builtInstaller)) { throw "Installer executable was not created: $builtInstaller" }
Copy-Item -LiteralPath $builtInstaller -Destination $target -Force

Invoke-Signing -Path $target

Write-Host "Created $target"
if ($SignCertificate) { Write-Host "Signed with $SignCertificate" }
else { Write-Host 'Unsigned. Pass -SignCertificate to sign; see Signing\README.md.' }
