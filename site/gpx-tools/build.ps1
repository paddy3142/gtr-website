# Builds network.json from GTR's GPX tracks (plus osm-paths.json) and copies it into ../trail-map.html.
# Run in Windows PowerShell 5.1:  powershell -ExecutionPolicy Bypass -File build.ps1
$S = $PSScriptRoot
Add-Type -Path "$S\Gpx.cs","$S\Net.cs","$S\Seg.cs" -ReferencedAssemblies System.Drawing, System.Xml, System.Core
$d = "$env:USERPROFILE\OneDrive - Bloody Simple\Gariwerd Trail Running\Signage\Claude"
$short = 'Cha','Pin','Bor','Sun','Bka','Ros','Mis'
$names = 'Subway Chatauqua loop','Subway Pinnacle loop','Subway Boronia loop','Subway Sundial loop','Subway Boroka','Subway Rosea','Subway MissingBits'
# MissingBits: strip short back-and-forth marks (used to show junctions) so they don't add distance
# marks AT a junction are kept (footbridge east end, clearing path on Rosea line, bank paths meet, Brambuk)
[Gpx]::Keep = [double[][]]@(@(-37.15105,142.53210),@(-37.16452,142.54134),@(-37.14815,142.53086),@(-37.15857,142.53012))
for($i=0;$i -lt 7;$i++){ $trk=[Gpx]::Densify([Gpx]::Load("$d\$($names[$i]).gpx"),8); if($short[$i] -eq 'Mis'){ $trk=[Gpx]::Despike($trk,60,60) }; [Net]::T.Add($trk); [Net]::Names.Add($short[$i]) }

function C($id,$la,$lo,$src){ [Seg]::Set($id,$la,$lo,$src) }
function K($id,$tr,$km,$src){ $p=[Seg]::AtKm($tr,$km); [Seg]::Set($id,$p.Lat,$p.Lon,$src) }
function P($id,$p,$src){ [Seg]::Set($id,$p.Lat,$p.Lon,$src) }
C cg -37.13867 142.51550 'all tracks start'
C bot -37.13822 142.51507 'junction'
C j5 -37.137483 142.511269 'from Pat: junction left of Bullaces Glen'
C sad -37.132134 142.514518 'OSM: Chatauqua Peak Walk meets GPT (Pat, 11 Dec)'
C peak -37.13492 142.51402 'turnaround'
C j2 -37.127101 142.516565 'OSM: Clematis Falls Walk turn-off (Pat, 11 Dec)'
C clem -37.12669 142.51568 'turnaround'
C j1 -37.133598 142.518922 'OSM: Chatauqua Peak Walk meets Mt Difficult Fireline (Pat, 11 Dec)'
C rec -37.135478 142.518516 'from Pat'
C bul -37.133994 142.507997 'from Pat'
C ven -37.139289 142.508828 'OSM: end of the Venus Baths path'
C gg -37.16668 142.51061 'on the path, split to fit map distances 1.0 / 0.7'
C j6 -37.138644 142.509168 'OSM: bridge path meets Wonderland Loop Walk, Venus Baths turn-off (Pat, 11 Dec)'
C j7 -37.13899 142.51413 'junction'
C j8 -37.14690 142.50351 'junction'
C j9 -37.14716 142.50270 'junction'
C spl -37.14774 142.50108 'turnaround'
C won -37.150577 142.503084 'OSM: carpark, where Loop Walk meets Grand Canyon path (Pat, 11 Dec)'
C tur -37.15914 142.49795 'turnaround (fixed)'
C pin -37.16005 142.51502 'junction'
C j10 -37.158541 142.510192 'from Pat'
C j11 -37.161889 142.514015 'from Pat'
C sdc -37.172737 142.514616 'from Pat'
C j12 -37.17495 142.51412 'junction'
C j13 -37.18424 142.52214 'junction'
P sdp ([Seg]::Far('Sun',7.28,7.75,-37.18424,142.52214)) 'turnaround'
C bel -37.17668 142.53925 'junction'
C dam -37.17298 142.54725 'turnaround'
C bra -37.15857 142.53012 'marked: Brambuk'
C j14 -37.15078 142.52502 'junction'
C hg -37.13920 142.51874 'junction'
C del -37.13103 142.52165 'junction'
C tan -37.150483 142.529755 'from Pat: west end of the footbridge (11 Dec)'
C jx -37.150532 142.530324 'OSM: Fyans Creek Loop meets the path north to Boronia Trail (Pat, 11 Dec)'


C j15 -37.145138 142.529755 'from Pat: Boronia Peak turn-off'
P bor ([Seg]::MaxEle('Bor',1.41,8.78)) 'highest point'
C rosc -37.179077 142.502097 'OSM: Mt Rosea Track trailhead (Pat, 11 Dec)'
C rosl -37.19697 142.50625 'turnaround'
C j18 -37.223037 142.543681 'from Pat: path from Borough Huts meets GPT (11 Dec)'
C rrt -37.226262 142.551118 'from Pat: Redman Rd Trailhead'
C dials -37.242626 142.585219 'from Pat: The Dials'
C rmb -37.262078 142.597572 'from Pat: Redmans Bluff'
C duw -37.286604 142.594382 'from Pat: Duwul (Mt William carpark)'
C bh -37.222819 142.539859 'from Pat'
C j17 -37.195293 142.561560 'from Pat'
C j16 -37.16452 142.54134 'marked: clearing path joins Rosea line'
C bmf -37.158696 142.533439 'from Pat'
C rnd -37.145266 142.503303 'from Pat'
C bka -37.12266 142.50322 'junction'
C mds -37.08766 142.50052 'junction'
$m0=38.97; $m1=48.20
C mdn -37.06783 142.49389 'turnaround east of Werdug Hiker Camp'
C wl -37.079051 142.499226 'from Pat'
C wh -37.066080 142.486947 'from Pat'

"--- stations"
foreach($k in [Seg]::St.Keys){ $v=[Seg]::St[$k]; "{0,-5} {1:N5},{2:N5}  {3}" -f $k,$v[0],$v[1],[Seg]::StSrc[$k] }

$E = @(
'cg,bot,.1','bot,rec,.5','rec,j1,.3','j1,j2,.7','j2,clem,.1','j2,sad,1.3','sad,peak,.3','sad,bul,1','j5,bot,.4','j5,j6,.2','j6,ven,.1','j5,bul,.5',
'cg,j7,.1','j7,j6,.5','j6,j8,1.3','j8,j9,.1','j9,spl,.2','j9,won,.6','won,tur,1.1','won,j10,1.3','j10,pin,.7','pin,cg,3.2','j10,gg,1','gg,j11,.7',
'sdc,j11,1.8','j11,pin,.5','sdc,j12,.2','j12,j13,1.4','sdp,j13,.2','j13,bel,3.6','bel,bra,2.5','bra,j14,1','j14,hg,1.4','hg,del,1.2','bel,dam,.8','hg,cg,.3','j14,tan,.5','bmf,tan,1.1','tan,jx,.25',
'bra,bmf,.3','bmf,jx,1.15','bmf,j16,1.1','jx,j15,.7','j15,bor,2.4','j15,del,1.9','j1,del,.6','jx,j16,2','j16,j17,4.3','j17,j18,4','j18,bh,.5','j18,rrt,.9','rrt,dials,4.4','dials,rmb,3.5','rmb,duw,5.1','bh,rosl,8','rosl,rosc,4.6','rosc,j12,1.7',
'j8,rnd,.2','rnd,bka,3.3','bka,mds,4.1','mds,sad,5.8','mds,wl,1.1','wl,wh,2.2','wh,mdn,1.3')
"--- segments"
$out=@()
# segments that no longer match fall back to the previous build (e.g. a track removed from a GPX file)
$prevNet = Get-Content "$S\network.json" -Raw | ConvertFrom-Json
# segments routed on OpenStreetMap paths by osm-paths.py replace the GPX for those segments
$osm = Get-Content "$S\osm-paths.json" -Raw | ConvertFrom-Json
# Werdug: the newer MissingBits takes a different route here, so keep the earlier checked paths
$keepPrev = 'rosc-j12','j10-gg','gg-j11'   # trimmed MissingBits no longer has the checked path here
foreach($e in $E){ $p=$e.Split(','); $op=$osm."$($p[0])|$($p[1])"
  if($op){ $km=0; $up=0; $dn=0; for($k=1;$k -lt $op.Count;$k++){ $km+=[Gpx]::Dist($op[$k-1][0],$op[$k-1][1],$op[$k][0],$op[$k][1]); $dz=$op[$k][2]-$op[$k-1][2]; if($dz -gt 0){$up+=$dz}else{$dn-=$dz} }
    "{0,-11} map {1,4} osm {2,5:N2} up {3,4:N0} dn {4,4:N0} pts {5}" -f "$($p[0])-$($p[1])",$p[2],($km/1000),$up,$dn,$op.Count
    $out += '{"a":"'+$p[0]+'","b":"'+$p[1]+'","km":'+[Seg]::F([math]::Round($km/1000,2))+',"up":'+[math]::Round($up)+',"dn":'+[math]::Round($dn)+',"src":"osm","p":['+(($op | ForEach-Object { '['+[Seg]::F($_[0])+','+[Seg]::F($_[1])+','+[Seg]::F($_[2])+']' }) -join ',')+']}'; continue }
  $r = if($keepPrev -contains "$($p[0])-$($p[1])"){ $null } else { [Seg]::Find($p[0],$p[1],[double]$p[2]) }
  if($r){ "{0,-11} map {1,4} gpx {2,5:N2} x{3:N2} up {4,4:N0} dn {5,4:N0} {6} pts {7}" -f "$($p[0])-$($p[1])",$p[2],$r.Km,$r.Ratio,$r.Up,$r.Down,$r.Track,$r.Pts.Count
    $pts = ($r.Pts | ForEach-Object { '[' + [Seg]::F($_[0]) + ',' + [Seg]::F($_[1]) + ',' + [Seg]::F($_[2]) + ']' }) -join ','
    $out += '{"a":"'+$p[0]+'","b":"'+$p[1]+'","km":'+[Seg]::F([math]::Round($r.Km,2))+',"up":'+[math]::Round($r.Up)+',"dn":'+[math]::Round($r.Down)+',"p":['+$pts+']}' }
  else { $old = $prevNet.seg | Where-Object { $_.a -eq $p[0] -and $_.b -eq $p[1] -and $_.p }
    if($old){ "$($p[0])-$($p[1]) map $($p[2]) KEPT FROM PREVIOUS BUILD ($($old.km) km)"; $out += ($old | ConvertTo-Json -Compress -Depth 5) }
    else { "$($p[0])-$($p[1]) map $($p[2]) NO GPX MATCH"; $out += '{"a":"'+$p[0]+'","b":"'+$p[1]+'","km":null,"p":null}' } } }
$st = ([Seg]::St.Keys | ForEach-Object { $v=[Seg]::St[$_]; '"'+$_+'":['+[Seg]::F([math]::Round($v[0],5))+','+[Seg]::F([math]::Round($v[1],5))+']' }) -join ','
$json = '{"st":{'+$st+'},"seg":['+($out -join ',')+']}'
$json | Out-File "$S\network.json" -Encoding ascii -NoNewline
"json bytes: " + (Get-Item "$S\network.json").Length
# copy into the trail map page, between its /*NET*/ and /*END*/ markers
$tm = "$S\..\trail-map.html"; $html = [IO.File]::ReadAllText($tm)
$a = $html.IndexOf('/*NET*/') + 7; $b = $html.IndexOf('/*END*/')
[IO.File]::WriteAllText($tm, $html.Substring(0,$a) + $json + $html.Substring($b), (New-Object Text.UTF8Encoding $false))
"trail-map.html updated"
