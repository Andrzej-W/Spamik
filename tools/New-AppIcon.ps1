<#
.SYNOPSIS
  Draws the application icons and saves them as .ico files.
.DESCRIPTION
  The icon shows an envelope that watches the mail with two eyes. Every application has its own colors.
  The drawing is defined on a 256 x 256 canvas.
  Small sizes use a simplified version, because details thinner than one pixel would become a blur.
#>
[CmdletBinding()]
param(
  # Folder with the projects of both applications.
  [string] $SourceDirectory = (Join-Path $PSScriptRoot '../src'),

  # Optional folder for a PNG file of every size, useful for checking the result.
  [string] $PreviewDirectory
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase

$sizes = 16, 20, 24, 28, 32, 40, 48, 64, 96, 128, 256
$culture = [Globalization.CultureInfo]::InvariantCulture

# Colors of the envelope: upper and lower part, edge of the flap, outline of the eyes.
$applications = @(
  @{ Name = 'Spamik'; Top = '#FF7A59'; Bottom = '#E0314F'; Flap = '#FFE9DF'; Outline = '#B3203C' }
  @{ Name = 'SpamikB'; Top = '#8E7BFF'; Bottom = '#4F2FD0'; Flap = '#ECE7FF'; Outline = '#3A2199' }
)

function New-Brush([string] $Color, [string] $EndColor) {
  $convert = { [Windows.Media.Color][Windows.Media.ColorConverter]::ConvertFromString($args[0]) }
  if ($EndColor) {
    return [Windows.Media.LinearGradientBrush]::new((& $convert $Color), (& $convert $EndColor), 90)
  }
  return [Windows.Media.SolidColorBrush]::new((& $convert $Color))
}

function New-Pen([string] $Color, [double] $Thickness) {
  $pen = [Windows.Media.Pen]::new((New-Brush $Color), $Thickness)
  $pen.StartLineCap = $pen.EndLineCap = $pen.LineJoin = 'Round'
  return $pen
}

function Get-IconBitmap([hashtable] $Colors, [int] $Size, [bool] $HasWarning) {
  $isSmall = $Size -le 24
  $visual = [Windows.Media.DrawingVisual]::new()
  $context = $visual.RenderOpen()
  $context.PushTransform([Windows.Media.ScaleTransform]::new($Size / 256, $Size / 256))

  # Envelope.
  $body = if ($isSmall) { [Windows.Rect]::new(8, 72, 240, 168) } else { [Windows.Rect]::new(14, 84, 228, 152) }
  $context.DrawRoundedRectangle((New-Brush $Colors.Top $Colors.Bottom), $null, $body, 34, 34)

  # Edge of the flap.
  $top = $body.Top + 26
  $flap = [string]::Format(
    $culture, 'M {0},{1} L 128,{2} L {3},{1}', $body.Left + 26, $top, $body.Top + 100, $body.Right - 26)
  $thickness = if ($isSmall) { 20 } else { 13 }
  $context.DrawGeometry($null, (New-Pen $Colors.Flap $thickness), [Windows.Media.Geometry]::Parse($flap))

  # Eyes looking over the top edge.
  $radius = if ($isSmall) { 42 } else { 41 }
  $pupil = if ($isSmall) { 21 } else { 19 }
  foreach ($x in 80, 176) {
    $outline = New-Pen $Colors.Outline $(if ($isSmall) { 13 } else { 7 })
    $context.DrawEllipse((New-Brush '#FFFFFF'), $outline, [Windows.Point]::new($x, 66), $radius, $radius)
    $context.DrawEllipse((New-Brush '#2A1B3D'), $null, [Windows.Point]::new($x + 8, 74), $pupil, $pupil)
    if (-not $isSmall) {
      $context.DrawEllipse((New-Brush '#FFFFFF'), $null, [Windows.Point]::new($x + 15, 66), 6.5, 6.5)
    }
  }

  if ($HasWarning) {
    $scale = if ($isSmall) { 1.25 } else { 1 }
    $center = [Windows.Point]::new(256 - (62 * $scale), 256 - (62 * $scale))
    $context.PushTransform([Windows.Media.ScaleTransform]::new($scale, $scale, $center.X, $center.Y))
    $context.DrawEllipse((New-Brush '#FFC83D'), (New-Pen '#3B2A00' 8), $center, 56, 56)
    $context.DrawLine(
      (New-Pen '#3B2A00' 17), [Windows.Point]::new($center.X, $center.Y - 28), [Windows.Point]::new($center.X, $center.Y + 5))
    $context.DrawEllipse((New-Brush '#3B2A00'), $null, [Windows.Point]::new($center.X, $center.Y + 29), 9.5, 9.5)
    $context.Pop()
  }

  $context.Pop()
  $context.Close()

  $target = [Windows.Media.Imaging.RenderTargetBitmap]::new($Size, $Size, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
  $target.Render($visual)
  return [Windows.Media.Imaging.FormatConvertedBitmap]::new($target, [Windows.Media.PixelFormats]::Bgra32, $null, 0)
}

function ConvertTo-Png($Bitmap) {
  $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
  $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($Bitmap))
  $stream = [IO.MemoryStream]::new()
  $encoder.Save($stream)
  return , $stream.ToArray()
}

# Uncompressed images are used for everything except the largest size, because some programs cannot read other formats.
function ConvertTo-IconImage($Bitmap) {
  $size = $Bitmap.PixelWidth
  $stride = $size * 4
  $pixels = [byte[]]::new($stride * $size)
  $Bitmap.CopyPixels($pixels, $stride, 0)

  $maskStride = [int]([Math]::Ceiling($size / 32) * 4)
  $stream = [IO.MemoryStream]::new()
  $writer = [IO.BinaryWriter]::new($stream)
  $writer.Write([int] 40)
  $writer.Write([int] $size)
  $writer.Write([int] ($size * 2))
  $writer.Write([int16] 1)
  $writer.Write([int16] 32)
  $writer.Write([byte[]]::new(24))
  for ($row = $size - 1; $row -ge 0; $row--) {
    $writer.Write($pixels, $row * $stride, $stride)
  }
  $writer.Write([byte[]]::new($maskStride * $size))
  $writer.Flush()
  return , $stream.ToArray()
}

function Save-Icon([hashtable] $Application, [bool] $HasWarning) {
  $name = $Application.Name + $(if ($HasWarning) { 'Warning' })
  $images = foreach ($size in $sizes) {
    $bitmap = Get-IconBitmap $Application $size $HasWarning
    if ($PreviewDirectory) {
      [IO.File]::WriteAllBytes((Join-Path $PreviewDirectory "$name-$size.png"), (ConvertTo-Png $bitmap))
    }
    $data = if ($size -eq 256) { ConvertTo-Png $bitmap } else { ConvertTo-IconImage $bitmap }
    [pscustomobject]@{ Size = $size; Data = $data }
  }

  $stream = [IO.MemoryStream]::new()
  $writer = [IO.BinaryWriter]::new($stream)
  $writer.Write([int16] 0)
  $writer.Write([int16] 1)
  $writer.Write([int16] $images.Count)
  $offset = 6 + (16 * $images.Count)
  foreach ($image in $images) {
    $writer.Write([byte] ($image.Size % 256))
    $writer.Write([byte] ($image.Size % 256))
    $writer.Write([int16] 0)
    $writer.Write([int16] 1)
    $writer.Write([int16] 32)
    $writer.Write([int] $image.Data.Length)
    $writer.Write([int] $offset)
    $offset += $image.Data.Length
  }
  foreach ($image in $images) {
    $writer.Write([byte[]] $image.Data)
  }
  $writer.Flush()
  $path = Join-Path $SourceDirectory "$($Application.Name)/Assets/$name.ico"
  [IO.File]::WriteAllBytes($path, $stream.ToArray())
  Write-Output "$path ($($stream.Length) bytes)"
}

$SourceDirectory = (Resolve-Path $SourceDirectory).Path
foreach ($application in $applications) {
  Save-Icon $application $false
  Save-Icon $application $true
}
