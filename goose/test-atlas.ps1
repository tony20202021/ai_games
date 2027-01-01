$ErrorActionPreference='Stop'
if(!('BuildAtlas' -as [type])){Add-Type -Path "$PSScriptRoot/BuildAtlas.cs"}
$sample=Import-Csv "$PSScriptRoot/results/atlas/map.csv"
foreach($row in $sample){
    if($row.terrain.Length -ne 10){throw 'Road width'}
    $x=[int]$row.suggestX
    if($x -ne -1 -and ($x -lt 104 -or $x -gt 536 -or ($x-104)%48 -or $row.terrain[($x-104)/48] -ne '.')){throw "Unsafe lane at $($row.distance)"}
}
foreach($gem in 'Y','P','R','B','G','C'){
    if(!($sample|Where-Object {$_.level -eq '1' -and $_.marks.Contains("+$gem")})){throw "Missing $gem pickup"}
}
$trial=Import-Csv "$PSScriptRoot/results/atlas/guided.csv"
if(!($trial|Where-Object {$_.frame -eq '8856' -and $_.goal -eq '392' -and $_.mask -eq '15'})){throw 'Missing guided turn'}
$folder=New-Item -ItemType Directory -Path "$PSScriptRoot/runs/atlas-check-$([guid]::NewGuid().ToString('N'))" -Force
$head='level,life,pass,part,t,distance,shift,quality,terrain,objects,x,mask,event,fuel,ammo,shield,rockets'
foreach($id in 0,1){
    $rows=@($head)
    foreach($d in 0,32,64,96,128,160,192,224,256){
        $road=if($d -eq 64){'....##....'}elseif($d -eq 128){'##########'}else{'..........'}
        $mark=if($d -eq 32){'Y200'}elseif($d -eq 192){'O320'}elseif($d -eq 96 -and $id -eq 0){'T488'}else{''}
        $ev=if($d -eq 192){'pickup1'}elseif($d -eq 256){'enter'}else{''}
        $rows+="3,3,0,0,$($d+$id),$d,2,290,$road,$mark,200,0,$ev,50,40,50,3"
    }
    $rows+='3,3,1,1,420,0,0,0,..........,,320,1,exit,45,95,50,3'
    $rows|Set-Content "$folder/$id.csv" -Encoding ASCII
}
[BuildAtlas]::Build([string[]]@("$folder/0.csv","$folder/1.csv","$folder/1.csv"),$folder.FullName,60,20,90,4)
$test=Import-Csv "$folder/map.csv"
if($test.Count -ne 9 -or $test[0].observations -ne 2){throw 'Duplicate trace'}
if($test[1].marks -ne '+Y200:2' -or $test[6].marks -ne 'A320:2'){throw 'Ground anchors'}
if($test[3].marks -or $test[4].suggestX -ne '-1'){throw 'Transient object or blocked row'}
foreach($file in '0.csv','1.csv','events.csv','tunnels.csv','map.csv'){Remove-Item -LiteralPath (Join-Path $folder.FullName $file)}
Remove-Item -LiteralPath $folder.FullName
'Atlas checks passed'
