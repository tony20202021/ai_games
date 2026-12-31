param([Parameter(Mandatory)][string]$HeldOut,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$root="$PSScriptRoot\runs"
$logs=@{}
$report=foreach($entry in Import-Csv $HeldOut){
    if($entry.position -notmatch '^([a-zA-Z0-9_-]+)/(\d+)$'){throw 'Invalid run or time'}
    $name=$Matches[1];$time=[int]$Matches[2]
    if(!$logs.ContainsKey($name)){$logs[$name]=[IO.File]::ReadAllLines("$root\$name\play.csv")}
    $a=$logs[$name][1+$time/3].Split(',')
    if($a[0] -ne "$time" -or $entry.old -ne 'RULD'.Substring([int]$a[6],1)){throw "Mismatched action in $name at $time"}
    # Consider each fork in isolation. No prior recommendation is active.
    $allow=$a[7] -eq '0' -and $a[8] -notin 'Shoot','Mine','Trap' -and $a[10] -notin 'early_turn','falling_bag'
    $change=$allow -and $entry.old -ne $entry.new
    [pscustomobject]@{position=$entry.position;aim=$a[8];reason=$a[10];fire=$a[7];eligible=[int]$allow;change=[int]$change;original=$entry.old;proposal=$entry.new;deaths=[int]$entry.old_deaths;after=if($change){[int]$entry.new_deaths}else{[int]$entry.old_deaths};points=[int]$entry.old_points;gain=if($change){[int]$entry.new_points}else{[int]$entry.old_points}}
}
$report|Export-Csv -NoTypeInformation -Encoding ASCII $OutputFile
$report|Where-Object eligible -eq 1|Measure-Object -Property change,deaths,after,points,gain -Sum|Select-Object Count,Property,Sum
