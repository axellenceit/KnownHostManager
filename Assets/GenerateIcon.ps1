Add-Type -AssemblyName PresentationCore
Add-Type -AssemblyName WindowsBase

$outputIcon = Join-Path $PSScriptRoot 'KnownHostManager.ico'
$previewPng = Join-Path $PSScriptRoot 'KnownHostManager-preview.png'
$sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
$images = [System.Collections.Generic.List[byte[]]]::new()

foreach ($size in $sizes) {
    $visual = [System.Windows.Media.DrawingVisual]::new()
    $scale = $size / 256.0
    $visual.Transform = [System.Windows.Media.ScaleTransform]::new($scale, $scale)
    $context = $visual.RenderOpen()

    $navy = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#121923')
    $panel = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#202B3A')
    $white = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#DCE6F2')
    $blue = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#80B2FF')
    $green = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#32C987')
    $darkGreen = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#082A20')
    $borderBrush = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#344256')

    $context.DrawRoundedRectangle($navy, $null, [System.Windows.Rect]::new(8, 8, 240, 240), 54, 54)
    $outerPen = [System.Windows.Media.Pen]::new($borderBrush, 4)
    $context.DrawRoundedRectangle($null, $outerPen, [System.Windows.Rect]::new(10, 10, 236, 236), 52, 52)
    $casePen = [System.Windows.Media.Pen]::new($white, 10)
    $context.DrawRoundedRectangle($panel, $casePen, [System.Windows.Rect]::new(44, 52, 168, 135), 19, 19)
    $headerPen = [System.Windows.Media.Pen]::new($white, 9)
    $context.DrawLine($headerPen, [System.Windows.Point]::new(45, 83), [System.Windows.Point]::new(211, 83))
    $blueBrush = [System.Windows.Media.BrushConverter]::new().ConvertFromString('#71A7FF')
    foreach ($x in @(61, 78, 95)) {
        $context.DrawEllipse($blueBrush, $null, [System.Windows.Point]::new($x, 65), 5, 5)
    }
    $promptPen = [System.Windows.Media.Pen]::new($blue, 12)
    $promptPen.StartLineCap = [System.Windows.Media.PenLineCap]::Round
    $promptPen.EndLineCap = [System.Windows.Media.PenLineCap]::Round
    $promptPen.LineJoin = [System.Windows.Media.PenLineJoin]::Round
    $context.DrawLine($promptPen, [System.Windows.Point]::new(78, 115), [System.Windows.Point]::new(101, 135))
    $context.DrawLine($promptPen, [System.Windows.Point]::new(101, 135), [System.Windows.Point]::new(78, 155))
    $context.DrawLine($promptPen, [System.Windows.Point]::new(121, 155), [System.Windows.Point]::new(145, 155))
    $context.DrawEllipse($green, $null, [System.Windows.Point]::new(189, 184), 35, 35)
    $checkPen = [System.Windows.Media.Pen]::new($darkGreen, 9)
    $checkPen.StartLineCap = [System.Windows.Media.PenLineCap]::Round
    $checkPen.EndLineCap = [System.Windows.Media.PenLineCap]::Round
    $checkPen.LineJoin = [System.Windows.Media.PenLineJoin]::Round
    $context.DrawLine($checkPen, [System.Windows.Point]::new(173, 184), [System.Windows.Point]::new(184, 195))
    $context.DrawLine($checkPen, [System.Windows.Point]::new(184, 195), [System.Windows.Point]::new(205, 171))
    $context.Close()

    $bitmap = [System.Windows.Media.Imaging.RenderTargetBitmap]::new($size, $size, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $memory = [System.IO.MemoryStream]::new()
    $encoder.Save($memory)
    $images.Add($memory.ToArray())
    $memory.Dispose()
    if ($size -eq 256) { [System.IO.File]::WriteAllBytes($previewPng, $images[$images.Count - 1]) }
}

$stream = [System.IO.File]::Create($outputIcon)
$writer = [System.IO.BinaryWriter]::new($stream)
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$sizes.Count)
$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -eq 256) { [byte]0 } else { [byte]$sizes[$i] }
    $writer.Write($dimension)
    $writer.Write($dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$images[$i].Length)
    $writer.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }
$writer.Dispose()
$stream.Dispose()
Write-Output "Wrote $outputIcon with sizes: $($sizes -join ', ')"
