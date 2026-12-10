param([double]$la0=-37.172,[double]$la1=-37.140,[double]$lo0=142.515,[double]$lo1=142.552,[int]$W=1400,[string]$out='area.png',[double]$km0=0,[double]$km1=999)
$S = "C:\Users\patdr\AppData\Local\Temp\claude\s\761165047467\scratchpad\gpx"
Add-Type -Path "$S\Gpx.cs","$S\Net.cs","$S\Seg.cs" -ReferencedAssemblies System.Drawing, System.Xml, System.Core
Add-Type -AssemblyName System.Drawing
$d = "$env:USERPROFILE\OneDrive - Bloody Simple\Gariwerd Trail Running\Signage\Claude"
$m = [Gpx]::Densify([Gpx]::Load("$d\Subway MissingBits.gpx"),8)
$net = Get-Content "$S\network.json" -Raw | ConvertFrom-Json
$kx=[math]::Cos(-37.15*[math]::PI/180); $sx=$W/(($lo1-$lo0)*$kx); $H=[int](($la1-$la0)*$sx)
function P($la,$lo){ New-Object System.Drawing.PointF ([float](($lo-$lo0)*$kx*$sx)),([float](($la1-$la)*$sx)) }
$bmp=New-Object System.Drawing.Bitmap $W,$H; $g=[System.Drawing.Graphics]::FromImage($bmp); $g.SmoothingMode='AntiAlias'; $g.Clear([System.Drawing.Color]::White)
$f=New-Object System.Drawing.Font 'Segoe UI',10,([System.Drawing.FontStyle]::Bold)
$pn=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255,150,150,150)),7
foreach($sg in $net.seg){ if(-not $sg.p){continue}; $pts=[System.Drawing.PointF[]]($sg.p | % { P $_[0] $_[1] }); if($pts.Count -gt 1){$g.DrawLines($pn,$pts)}
  $mid=$sg.p[[int]($sg.p.Count/2)]; $q=P $mid[0] $mid[1]; $g.DrawString("$($sg.a)-$($sg.b) $($sg.km)",(New-Object System.Drawing.Font 'Segoe UI',8),[System.Drawing.Brushes]::DimGray,$q.X+3,$q.Y+3) }
# Mis track in red with km labels every 0.25 km, only within window
$pr=New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(200,220,30,30)),2.5
$prev=$null; $next=0
foreach($p in $m){ $km=$p.D/1000; $q=P $p.Lat $p.Lon; $inside = ($p.Lat -gt $la0 -and $p.Lat -lt $la1 -and $p.Lon -gt $lo0 -and $p.Lon -lt $lo1 -and $km -ge $km0 -and $km -le $km1)
  if($inside -and $prev){ $g.DrawLine($pr,$prev,$q) }; $prev= if($inside){$q}else{$null}
  if($inside -and $km -ge $next){ $g.FillEllipse([System.Drawing.Brushes]::Red,$q.X-2,$q.Y-2,4,4); $g.DrawString(('{0:N2}' -f $km),(New-Object System.Drawing.Font 'Segoe UI',7),[System.Drawing.Brushes]::Red,$q.X+2,$q.Y-12) }
  if($km -ge $next){ $next = [math]::Floor($km/0.25)*0.25+0.25 } }
foreach($k in $net.st.PSObject.Properties){ $v=$k.Value; $q=P $v[0] $v[1]; $g.FillEllipse([System.Drawing.Brushes]::Black,$q.X-5,$q.Y-5,10,10); $g.DrawString($k.Name,$f,[System.Drawing.Brushes]::Blue,$q.X+6,$q.Y-16) }
$px=1000/(111320*$kx)*$kx*$sx; $g.DrawLine((New-Object System.Drawing.Pen ([System.Drawing.Color]::Black),3),10,$H-15,[float](10+$px),$H-15); $g.DrawString('1 km',$f,[System.Drawing.Brushes]::Black,10,$H-35)
$ms=New-Object IO.MemoryStream; $bmp.Save($ms,[System.Drawing.Imaging.ImageFormat]::Png); [IO.File]::WriteAllBytes((Join-Path $S $out),$ms.ToArray()); $g.Dispose(); $bmp.Dispose(); "saved $out $W x $H"
