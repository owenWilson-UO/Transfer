# Regenerate the four transparent HUD masks on Windows.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$folder = New-Item -ItemType Directory -Force -Path "$PSScriptRoot/../Assets/Lab/Resources/Glyphs"
function Get-Vertices([float[]]$v) {
    for ($i=0;$i -lt $v.Length;$i+=2) {
        [Drawing.PointF]::new($v[$i],$v[$i+1])
    }
}
function Fill-Shape([float[]]$v) {
    $g.FillPolygon([Drawing.Brushes]::White,[Drawing.PointF[]](Get-Vertices $v))
}
function Draw-Stroke([float]$width,[float[]]$v) {
    $pen=[Drawing.Pen]::new([Drawing.Color]::White,$width)
    $pen.StartCap=$pen.EndCap=$pen.LineJoin='Round'
    $g.DrawLines($pen,[Drawing.PointF[]](Get-Vertices $v))
    $pen.Dispose()
}
foreach ($name in 'Slow','Transfer','Psylink','Ignition') {
    $image=[Drawing.Bitmap]::new(256,256)
    $g=[Drawing.Graphics]::FromImage($image)
    $g.SmoothingMode='AntiAlias'
    $g.ScaleTransform(2.56,2.56)
    switch ($name) {
        'Slow' {
            Draw-Stroke 8 (22,9,78,9)
            Draw-Stroke 8 (22,91,78,91)
            Draw-Stroke 8 (28,10,28,27,51,50,72,72,72,90)
            Draw-Stroke 8 (72,10,72,27,49,50,28,72,28,90)
            Fill-Shape (32,25,68,25,50,44)
            Fill-Shape (31,81,50,65,69,81)
            Draw-Stroke 5 (5,41,25,41)
            Draw-Stroke 5 (14,53,31,53)
            Draw-Stroke 5 (75,59,95,59)
            Draw-Stroke 5 (69,47,86,47)
        }
        'Transfer' {
            # Split blade, crossguard, insulated grip and two offset trails.
            Fill-Shape (36,53,76,13,96,4,46,62)
            Fill-Shape (51,66,94,16,85,41,59,67)
            Draw-Stroke 8 (24,51,50,77)
            Fill-Shape (6,82,27,61,39,73,18,94,9,95,5,91)
            Draw-Stroke 5 (11,39,32,18)
            Draw-Stroke 5 (26,37,54,9)
        }
        'Psylink' {
            $g.TranslateTransform(50,50)
            $g.RotateTransform(45)
            $pen=[Drawing.Pen]::new([Drawing.Color]::White,10)
            $pen.StartCap=$pen.EndCap='Round'
            foreach ($turn in 1,2) {
                $g.DrawArc($pen,-18,-52,36,36,180,180)
                $g.DrawLine($pen,-18,-34,-18,-14)
                $g.DrawLine($pen,18,-34,18,-14)
                $g.DrawArc($pen,-18,-32,36,36,0,53)
                $g.DrawArc($pen,-18,-32,36,36,127,53)
                Draw-Stroke 6 (-33,-6,-43,-6)
                $g.RotateTransform(180)
            }
            Draw-Stroke 10 (0,-19,0,19)
            $pen.Dispose()
        }
        'Ignition' {
            $p=[Drawing.Drawing2D.GraphicsPath]::new()
            $p.AddBezier(39,95,5,84,5,54,24,32)
            $p.AddBezier(24,32,22,43,28,48,31,49)
            $p.AddBezier(31,49,29,28,59,18,50,1)
            $p.AddBezier(50,1,75,13,74,34,69,46)
            $p.AddBezier(69,46,76,44,80,36,80,32)
            $p.AddBezier(80,32,98,65,84,86,62,95)
            $p.AddBezier(62,95,70,77,55,67,55,52)
            $p.AddBezier(55,52,48,65,31,77,39,95)
            $g.FillPath([Drawing.Brushes]::White,$p)
            $p.Dispose()
        }
    }
    $g.Dispose()
    $image.Save((Join-Path $folder.FullName "$name.png"),[Drawing.Imaging.ImageFormat]::Png)
    $image.Dispose()
}
