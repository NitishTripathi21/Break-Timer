$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$assetPath = Join-Path $root 'src\BreakReminder\Assets'
$previewPath = Join-Path $root 'artifacts\tray-preview'
New-Item -ItemType Directory -Force -Path $assetPath, $previewPath | Out-Null

function New-TrayBitmap([string]$state, [int]$size) {
    $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.Clear([System.Drawing.Color]::Transparent)

        $inset = [Math]::Max(1, [int]($size * 0.08))
        $face = [System.Drawing.RectangleF]::new($inset, $inset, $size - 2 * $inset - 1, $size - 2 * $inset - 1)
        $ringColor = if ($state -eq 'paused') { '#71808A' } else { '#087C78' }
        $faceColor = if ($state -eq 'break') { '#FFF2D9' } elseif ($state -eq 'paused') { '#E6ECEF' } else { '#F8FCFD' }

        $faceBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml($faceColor))
        $ringPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml($ringColor), [Math]::Max(1, [int]($size * 0.11)))
        $handPen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#24313A'), [Math]::Max(1, [int]($size * 0.12)))
        $handPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $handPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        try {
            $graphics.FillEllipse($faceBrush, $face)
            $graphics.DrawEllipse($ringPen, $face)

            $centerX = $size * 0.5
            $centerY = $size * 0.5
            $graphics.DrawLine($handPen, $centerX, $centerY, $centerX, $size * 0.25)
            $graphics.DrawLine($handPen, $centerX, $centerY, $size * 0.73, $size * 0.62)
            $centerBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#09B8B1'))
            try { $graphics.FillEllipse($centerBrush, $size * 0.42, $size * 0.42, $size * 0.16, $size * 0.16) } finally { $centerBrush.Dispose() }

            if ($state -eq 'break') {
                $indicatorBrush = [System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#FFAD1F'))
                try { $graphics.FillEllipse($indicatorBrush, $size * 0.68, $size * 0.68, $size * 0.24, $size * 0.24) } finally { $indicatorBrush.Dispose() }
            } elseif ($state -eq 'paused') {
                $pausePen = [System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#71808A'), [Math]::Max(1, [int]($size * 0.1)))
                try {
                    $graphics.DrawLine($pausePen, $size * 0.34, $size * 0.70, $size * 0.34, $size * 0.84)
                    $graphics.DrawLine($pausePen, $size * 0.47, $size * 0.70, $size * 0.47, $size * 0.84)
                } finally { $pausePen.Dispose() }
            }
        } finally {
            $faceBrush.Dispose()
            $ringPen.Dispose()
            $handPen.Dispose()
        }

        return $bitmap
    } finally {
        $graphics.Dispose()
    }
}

function Write-MultiSizeIcon([string]$path, [string]$state) {
    $sizes = @(16, 20, 24, 32, 48, 64)
    $images = @()
    foreach ($size in $sizes) {
        $bitmap = New-TrayBitmap $state $size
        try {
            $stream = [System.IO.MemoryStream]::new()
            try {
                $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
                $images += ,@($size, $stream.ToArray())
            } finally { $stream.Dispose() }
        } finally { $bitmap.Dispose() }
    }

    Write-IconFile $path $images
}

function Write-IconFile([string]$path, [object[]]$images) {
    $output = [System.IO.File]::Open($path, [System.IO.FileMode]::Create)
    $writer = [System.IO.BinaryWriter]::new($output)
    try {
        $writer.Write([uint16]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]$images.Count)
        $offset = 6 + (16 * $images.Count)
        foreach ($image in $images) {
            $size = $image[0]
            $bytes = $image[1]
            $dimension = if ($size -ge 256) { 0 } else { $size }
            $writer.Write([byte]$dimension)
            $writer.Write([byte]$dimension)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([uint16]1)
            $writer.Write([uint16]32)
            $writer.Write([uint32]$bytes.Length)
            $writer.Write([uint32]$offset)
            $offset += $bytes.Length
        }
        foreach ($image in $images) { $writer.Write([byte[]]$image[1]) }
    } finally {
        $writer.Dispose()
        $output.Dispose()
    }
}

function Write-LogoIcon([string]$path) {
    $logoPath = Join-Path $assetPath 'Artwork\Logo.png'
    $logo = [System.Drawing.Image]::FromFile($logoPath)
    $images = @()
    try {
        foreach ($size in @(16, 20, 24, 32, 48, 64, 256)) {
            $bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.Clear([System.Drawing.Color]::Transparent)
                $graphics.DrawImage($logo, [System.Drawing.Rectangle]::new(0, 0, $size, $size), 0, 0, $logo.Width, $logo.Height, [System.Drawing.GraphicsUnit]::Pixel)
                $stream = [System.IO.MemoryStream]::new()
                try {
                    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
                    $images += ,@($size, $stream.ToArray())
                } finally { $stream.Dispose() }
            } finally {
                $graphics.Dispose()
                $bitmap.Dispose()
            }
        }
    } finally { $logo.Dispose() }

    Write-IconFile $path $images
}

foreach ($state in @('work', 'break', 'paused')) {
    $name = (Get-Culture).TextInfo.ToTitleCase($state)
    Write-MultiSizeIcon (Join-Path $assetPath "Tray$name.ico") $state
    $preview = New-TrayBitmap $state 256
    try { $preview.Save((Join-Path $previewPath "$state.png"), [System.Drawing.Imaging.ImageFormat]::Png) } finally { $preview.Dispose() }
}

Write-LogoIcon (Join-Path $assetPath 'App.ico')
Write-Host "Generated high-contrast tray icons in $assetPath"
