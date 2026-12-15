# Run from repository root. Plate art plus exact geometric masks for uGUI.
Add-Type -AssemblyName System.Drawing
$ui = "$PWD/Game/Assets/Resources/UI/Tune"
$hud = "$PWD/Game/Assets/Resources/HUD"
New-Item -ItemType Directory -Force $ui | Out-Null
function Start-Tile($w,$h){
 $script:b=[Drawing.Bitmap]::new($w,$h)
 $script:g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.InterpolationMode='HighQualityBicubic'
}
function Fill-Ink($color){[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml("#$color"))}
function Add-Poly($c,$pts){
 $q=[Collections.Generic.List[Drawing.PointF]]::new()
 for($j=0;$j -lt $pts.Length;$j+=2){$q.Add([Drawing.PointF]::new($pts[$j],$pts[$j+1]))}
 $g.FillPolygon((Fill-Ink $c),$q.ToArray())
}
function Save-Tile($path){$g.Dispose();$b.Save("$path.png",[Drawing.Imaging.ImageFormat]::Png);$b.Dispose()}
Start-Tile 512 512
$img=[Drawing.Image]::FromFile("$PSScriptRoot/tune_plate.png")
$g.DrawImage($img,0,0,512,512)
$img.Dispose()
for($i=0;$i -lt 12;$i++){
 $x=256+184*[Math]::Sin($i*[Math]::PI/6);$y=256-184*[Math]::Cos($i*[Math]::PI/6)
 $g.FillEllipse((Fill-Ink '55393a'),[float]($x-32),[float]($y-32),64,64)
 $g.FillEllipse((Fill-Ink '19121b'),[float]($x-28),[float]($y-28),56,56)
}
Save-Tile "$ui/tune_dial"
Start-Tile 32 220
Add-Poly '231720' @(16,0,32,49,24,54,22,183,31,201,18,220,14,220,1,201,10,183,8,54,0,49)
Add-Poly 'fff5dd' @(16,10,28,45,20,50,18,185,26,201,16,215,6,201,14,185,12,50,4,45)
Add-Poly '372328' @(16,25,20,40,16,46,12,40)
Save-Tile "$ui/tune_needle_solid"
Start-Tile 32 220
Add-Poly 'ffffff' @(16,1,32,50,16,40,0,50)
foreach($j in 58,99,140,181){$g.FillRectangle([Drawing.Brushes]::White,10,$j,12,25)}
Save-Tile "$ui/tune_needle_dash"
Start-Tile 96 96
$g.DrawEllipse([Drawing.Pen]::new((Fill-Ink '24151d'),15),8,8,80,80)
$g.DrawEllipse([Drawing.Pen]::new((Fill-Ink 'ffcb55'),9),8,8,80,80)
Save-Tile "$ui/tune_groove_gold"
Start-Tile 48 48
Add-Poly '341e22' @(24,0,32,15,48,24,32,32,24,48,16,32,0,24,16,15)
Add-Poly 'ffda73' @(24,6,29,19,42,24,29,29,24,42,19,29,6,24,19,19)
Save-Tile "$ui/tune_groove_star"
Start-Tile 360 96
foreach($m in 0,4,8,11){
 $w=360-$m;$h=96-$m;$r=14+$m
 $color=@{0='1b111b';4='ac7144';8='4c2927';11='241924'}[$m]
 Add-Poly $color @($r,$m,(360-$r),$m,$w,$r,$w,(96-$r),(360-$r),$h,$r,$h,$m,(96-$r),$m,$r)
}
foreach($x in 18,342){foreach($y in 18,78){$g.FillEllipse((Fill-Ink 'bd844e'),($x-4),($y-4),8,8)}}
Save-Tile "$hud/life_frame"
Start-Tile 64 96
foreach($y in 3,82){$g.FillRectangle((Fill-Ink 'c18b53'),4,$y,56,11)}
foreach($x in 6,54){$g.FillRectangle((Fill-Ink '935438'),$x,14,4,68)}
$g.DrawLines([Drawing.Pen]::new((Fill-Ink '9dbbbc'),3),[Drawing.Point[]]@('14,15','17,32','40,60','48,81'))
$g.DrawLines([Drawing.Pen]::new((Fill-Ink '9dbbbc'),3),[Drawing.Point[]]@('50,15','47,32','24,60','16,81'))
Save-Tile "$hud/life_sand_icon"
