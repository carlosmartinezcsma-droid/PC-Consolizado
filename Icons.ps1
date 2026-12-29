Add-Type -AssemblyName System.Drawing
foreach($name in 'inicio','web'){
 $b=New-Object System.Drawing.Bitmap 384,384
 $g=[Drawing.Graphics]::FromImage($b)
 $g.SmoothingMode='AntiAlias'
 $g.Clear([Drawing.Color]::FromArgb(8,22,48))
 $pen=New-Object Drawing.Pen ([Drawing.Color]::FromArgb(104,211,255)),12
 if($name -eq 'web'){
  $g.DrawEllipse($pen,59,59,266,266);$g.DrawEllipse($pen,133,59,118,266)
  $g.DrawLine($pen,71,144,313,144);$g.DrawLine($pen,71,240,313,240)
 }else{
  $g.DrawRectangle($pen,50,82,284,194);$g.DrawLine($pen,123,308,261,308)
  $g.FillPolygon([Drawing.Brushes]::White,[Drawing.Point[]]@([Drawing.Point]::new(158,125),[Drawing.Point]::new(158,233),[Drawing.Point]::new(247,179)))
 }
 $b.Save("$pwd\$app\assets\logos\$name.png",[Drawing.Imaging.ImageFormat]::Png)
 $pen.Dispose();$g.Dispose();$b.Dispose()
}
