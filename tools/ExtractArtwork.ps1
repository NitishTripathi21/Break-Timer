$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $root 'Images\GPH.png'
$artworkPath = Join-Path $root 'src\BreakReminder\Assets\Artwork'
$assetPath = Join-Path $root 'src\BreakReminder\Assets'
New-Item -ItemType Directory -Force -Path $artworkPath | Out-Null

$source = [System.Drawing.Image]::FromFile($sourcePath)

function Export-Crop([string]$name, [int]$x, [int]$y, [int]$width, [int]$height) {
    $target = [System.Drawing.Bitmap]::new($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($target)
    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.DrawImage($source, [System.Drawing.Rectangle]::new(0, 0, $width, $height), $x, $y, $width, $height, [System.Drawing.GraphicsUnit]::Pixel)
        $target.Save((Join-Path $artworkPath $name), [System.Drawing.Imaging.ImageFormat]::Png)
    } finally {
        $graphics.Dispose()
        $target.Dispose()
    }
}

function Export-Icon([string]$name, [int]$x, [int]$y, [int]$size) {
    $target = [System.Drawing.Bitmap]::new(64, 64, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($target)
    try {
        $graphics.Clear([System.Drawing.Color]::Transparent)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.DrawImage($source, [System.Drawing.Rectangle]::new(0, 0, 64, 64), $x, $y, $size, $size, [System.Drawing.GraphicsUnit]::Pixel)
        $handle = $target.GetHicon()
        $icon = [System.Drawing.Icon]::FromHandle($handle)
        try {
            $stream = [System.IO.File]::Open((Join-Path $assetPath $name), [System.IO.FileMode]::Create)
            try { $icon.Save($stream) } finally { $stream.Dispose() }
        } finally {
            $icon.Dispose()
        }
    } finally {
        $graphics.Dispose()
        $target.Dispose()
    }
}

try {
    # The source sheet contains the three tray states across its top row.
    Export-Icon 'TrayWork.ico' 225 70 210
    Export-Icon 'TrayBreak.ico' 660 70 210
    Export-Icon 'TrayPaused.ico' 1120 70 210
    # Reusable artwork crops from the labeled source sheet.
    Export-Crop 'Logo.png' 225 70 210 210
    Export-Crop 'Confetti.png' 35 710 560 250
    Export-Crop 'Coffee.png' 610 680 210 250
    Export-Crop 'Hourglass.png' 805 690 210 230
    Export-Crop 'Laptop.png' 1210 690 300 240
} finally {
    $source.Dispose()
}

Write-Host "Extracted artwork into $artworkPath"
