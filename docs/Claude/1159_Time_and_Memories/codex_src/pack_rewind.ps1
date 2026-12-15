# Run in PowerShell from the repository root. Single texture, five columns, top row first.
Add-Type -AssemblyName System.Drawing
$source = [Drawing.Bitmap]::new("$PSScriptRoot/rewind_source.png")
$atlas = [Drawing.Bitmap]::new(1360,960)
$gfx = [Drawing.Graphics]::FromImage($atlas)
$gfx.InterpolationMode = 'HighQualityBicubic'
$gfx.PixelOffsetMode = 'HighQuality'
try {
    if ($source.Width -ne 1619 -or $source.Height -ne 971) {throw "Check plate bounds"}
    $xx = 0,341,652,965,1281,1619
    $yy = 0,330,653,971
    for ($i=0; $i -lt 15; $i++) {
        $col = $i % 5
        $row = [int][Math]::Floor($i / 5)
        $left = $xx[$col+1]; $right = 0; $bottom = 0; $top = $yy[$row+1]
        # Normalize the transparent and opaque ends of the matte, retaining antialiasing.
        for ($y=$yy[$row]; $y -lt $yy[$row+1]; $y++) {
            for ($x=$xx[$col]; $x -lt $xx[$col+1]; $x++) {
                $c = $source.GetPixel($x,$y)
                $a = [Math]::Clamp([int](($c.A-60)*255/161),0,255)
                $source.SetPixel($x,$y,[Drawing.Color]::FromArgb($a,$c))
                if ($a -lt 128) {continue}
                if ($x -lt $left) { $left = $x }
                if ($x -gt $right) { $right = $x }
                if ($y -lt $top) { $top = $y }
                if ($y -gt $bottom) { $bottom = $y }
            }
        }
        $w = $right-$left+1; $h = $bottom-$top+1
        Write-Output "$i : $left $top $w $h"
        $dh = if ($i -eq 10 -or $i -eq 11 -or $i -eq 14) {238} else {294}
        $dw = [Math]::Min(254,[int]($dh*$w/$h))
        $dst = [Drawing.Rectangle]::new([int](272*$col+(272-$dw)/2),[int](320*$row+(320-$dh)/2),$dw,$dh)
        $gfx.DrawImage($source,$dst,$left,$top,$w,$h,[Drawing.GraphicsUnit]::Pixel)
    }
    $atlas.Save("$PWD/Game/Assets/Resources/TimeArt/RewindType.png",[Drawing.Imaging.ImageFormat]::Png)
} finally { $source.Dispose(); $gfx.Dispose(); $atlas.Dispose() }
