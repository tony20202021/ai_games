param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$ref=@(Import-Csv "$root\reference\scores.csv")
$new=@(Import-Csv "$root\candidate\scores.csv")
if (!$ref.Count -or $ref.Count -ne $new.Count) {throw 'Incomplete comparison'}
$third=Test-Path "$root\round3.png"
$round=if ($third) {'3'} else {'2'}
$bricks=if ($third) {'42'} else {'66'}
$rows=for ($i=0;$i -lt $ref.Count;$i++) {
    $id=$i+1
    $matched=$true
    $a=Import-Csv "$root\reference\$id-tracking.csv"
    $b=Import-Csv "$root\candidate\$id-tracking.csv"
    if (!$a -or !$b) {throw "Missing tracking data $id"}
    foreach ($field in 'x','y','vx','vy','paddle','bricks','reserves','round') {
        if ($a[0].$field -ne $b[0].$field) {$matched=$false}
    }
    if ($ref[$i].Seed -ne $new[$i].Seed -or $a[0].round -ne $round -or $a[0].bricks -ne $bricks) {throw "Invalid start $id"}
    $oldOffsets=@(Import-Csv "$root\reference\$id-shots.csv" | ForEach-Object {$_.offset})
    $newOffsets=@(Import-Csv "$root\candidate\$id-shots.csv" | ForEach-Object {$_.offset})
    [pscustomobject]@{
        Seed=$ref[$i].Seed
        Matched=$matched
        X=$a[0].x
        Old=[int]$ref[$i].Reward
        New=[int]$new[$i].Reward
        Delta=[int]$new[$i].Reward-[int]$ref[$i].Reward
        OldOffsets=$oldOffsets -join ' '
        NewOffsets=$newOffsets -join ' '
        OldLaserFrames=@($a|Where-Object laser -eq 1).Count
        NewLaserFrames=@($b|Where-Object laser -eq 1).Count
        OldAboveMs=[int]$ref[$i].AboveMs
        NewAboveMs=[int]$new[$i].AboveMs
    }
}
$rows | Export-Csv "$root\paired.csv" -NoTypeInformation -Encoding UTF8
$rows | Format-Table Seed,Matched,X,Old,New,Delta,OldLaserFrames,NewLaserFrames,OldAboveMs,NewAboveMs
. "$PSScriptRoot\..\ranking.ps1"
Measure-PolicyResults baseline @($ref|Where-Object {$rows[([int]$_.Episode-1)].Matched})
Measure-PolicyResults candidate @($new|Where-Object {$rows[([int]$_.Episode-1)].Matched})
