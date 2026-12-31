param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$shots=foreach($p in Get-ChildItem "$root\*\play-end.png"){
$log=[IO.File]::ReadAllLines("$($p.DirectoryName)\play.csv")
for($i=2;$i -lt $log.Length-20;$i++){
$v=$log[$i].Split(',');if($v[7] -ne '1'){continue}
$u=$log[$i-1].Split(',');if($u[1] -eq '-1'){continue}
$x=[int]$v[1]-[int]$u[1];$y=[int]$v[2]-[int]$u[2]
$d=if([Math]::Abs($x) -gt [Math]::Abs($y) -and [Math]::Abs($x) -ge 3){if($x -gt 0){0}else{2}}elseif([Math]::Abs($y) -ge 3){if($y -gt 0){3}else{1}}else{-1}
$end=$log[$i+20].Split(',')
[pscustomobject]@{series=$p.Directory.Parent.Name;run=$p.Directory.Name;frame=$v[0];align=if($d -eq -1){'unknown'}elseif($d -eq [int]$v[6]){'aligned'}else{'turn'};last=[int]$v[3] -le 3;gain=[int]$end[13]-[int]$v[13]}
}
}
$shots|Export-Csv "$root\shots.csv" -NoTypeInformation -Encoding ASCII
$shots|Group-Object {$_.run.Split('-')[1]},'align','last'|ForEach-Object {$a=$_.Group;"$($_.Name) n=$($a.Count) >=250=$(@($a|Where-Object gain -ge 250).Count) mean=$(($a|Measure-Object gain -Average).Average)"}
