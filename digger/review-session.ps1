param([Parameter(Mandatory)][string]$Source,[Parameter(Mandatory)][string]$Folder,[int]$Delay=0)
$ErrorActionPreference='Stop'
$src=(Resolve-Path -LiteralPath $Source).Path
if(!(Test-Path -LiteralPath "$src/play-end.png")){throw 'Recording is not finished'}
$frames=$points=$shots=0
foreach($line in [IO.File]::ReadLines("$src/play.csv")){
    if($line.StartsWith('frame,')){continue}
    $row=$line.Split(',')
    if($row.Length -lt 17 -or [int]$row[0] -ne $frames){throw "Incomplete recording near $frames"}
    $frames+=3
    $shots+=[int]$row[7]
    $points=[Math]::Max($points,[int]$row[13])
}
if(!$frames){throw 'Empty recording'}
$root=(New-Item $Folder -ItemType Directory).FullName
$dir=(New-Item "$root/0-watch" -ItemType Directory).FullName
foreach($file in 'play-start.png','play-end.png','play.csv','play.frames.gz'){
    Copy-Item -LiteralPath "$src/$file" -Destination $dir
}
'start,delay,order,variant,frames,points,shots',"0,$Delay,0,watch,$frames,$points,$shots"|Set-Content "$root/comparison.csv" -Encoding ASCII
foreach($s in 'boards','route-report','analyze','incidents','stage-report','bag-trace','triage'){
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/$s.ps1" -Folder $root|Out-Null
    if($LASTEXITCODE){throw "Failed at $s"}
}
Get-Content "$root/stages.csv"
