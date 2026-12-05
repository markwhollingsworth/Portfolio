<#
.SYNOPSIS
    Makes small JPEG thumbnails for the photography grid.

.DESCRIPTION
    For each image in Portfolio.UI/wwwroot/img/photography (and its subfolders), writes
    thumbs/<name>.jpg next to it, no larger than -MaxSize pixels on the long edge. The site uses
    these automatically for the grid and home page, and loads the full image only when a photo is
    opened. Thumbnails that are newer than their source are skipped, so it is quick to run again.

.EXAMPLE
    ./tools/New-PhotoThumbnails.ps1
.EXAMPLE
    ./tools/New-PhotoThumbnails.ps1 -MaxSize 1000 -Force
#>
[CmdletBinding()]
param(
    [string] $PhotoFolder = (Join-Path $PSScriptRoot '..\Portfolio.UI\wwwroot\img\photography'),
    [int] $MaxSize = 800,
    [ValidateRange(1, 100)] [int] $Quality = 80,
    [switch] $Force
)

Add-Type -AssemblyName System.Drawing

$jpegCodec = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$encoderParams = New-Object System.Drawing.Imaging.EncoderParameters 1
$encoderParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality, [long]$Quality)

# EXIF orientation value -> the rotation that puts the picture upright.
$rotations = @{
    2 = 'RotateNoneFlipX'; 3 = 'Rotate180FlipNone'; 4 = 'Rotate180FlipX'; 5 = 'Rotate90FlipX'
    6 = 'Rotate90FlipNone'; 7 = 'Rotate270FlipX'; 8 = 'Rotate270FlipNone'
}

$sources = Get-ChildItem -Path $PhotoFolder -Recurse -File -Include *.jpg, *.jpeg, *.png |
    Where-Object { $_.Directory.Name -ne 'thumbs' }

$made = 0
foreach ($source in $sources) {
    $thumbFolder = Join-Path $source.DirectoryName 'thumbs'
    $target = Join-Path $thumbFolder ($source.BaseName + '.jpg')

    if (-not $Force -and (Test-Path $target) -and (Get-Item $target).LastWriteTime -ge $source.LastWriteTime) {
        continue
    }

    New-Item -ItemType Directory -Force -Path $thumbFolder | Out-Null

    $image = [System.Drawing.Image]::FromFile($source.FullName)
    try {
        if ($image.PropertyIdList -contains 0x0112) {
            $orientation = [BitConverter]::ToUInt16($image.GetPropertyItem(0x0112).Value, 0)
            if ($rotations.ContainsKey([int]$orientation)) {
                $image.RotateFlip([System.Drawing.RotateFlipType]$rotations[[int]$orientation])
            }
        }

        $scale = [Math]::Min(1.0, $MaxSize / [Math]::Max($image.Width, $image.Height))
        $width = [Math]::Max(1, [int][Math]::Round($image.Width * $scale))
        $height = [Math]::Max(1, [int][Math]::Round($image.Height * $scale))

        $thumb = New-Object System.Drawing.Bitmap $width, $height
        try {
            $graphics = [System.Drawing.Graphics]::FromImage($thumb)
            try {
                $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $graphics.Clear([System.Drawing.Color]::White)
                $graphics.DrawImage($image, 0, 0, $width, $height)
            }
            finally { $graphics.Dispose() }

            $thumb.Save($target, $jpegCodec, $encoderParams)
        }
        finally { $thumb.Dispose() }
    }
    finally { $image.Dispose() }

    $made++
    Write-Host "Thumbnail: $target"
}

Write-Host "$made thumbnail(s) written; $($sources.Count - $made) already up to date."
