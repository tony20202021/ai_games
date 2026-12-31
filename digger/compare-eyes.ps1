param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$before=@(Import-Csv "$root/incidents.csv")
& "$PSScriptRoot/incidents.ps1" -Folder $root -DetectHobbins
$after=@(Import-Csv "$root/incidents-eyes.csv")
if($before.Count -ne $after.Count){throw 'Different grave counts'}
$report=for($i=0;$i -lt $before.Count;$i++){
    $a=$before[$i];$b=$after[$i]
    if($a.run -ne $b.run -or $a.grave -ne $b.grave){throw 'Different graves'}
    if([int]$b.peakCrowd -lt [int]$a.peakCrowd){throw 'Lost enemy'}
    [pscustomobject]@{
        run=$a.run;grave=$a.grave;aim=$a.aim;reason=$a.reason
        before=$a.peakCrowd;after=$b.peakCrowd
        oldDistance=$a.nearestPixels;newDistance=$b.nearestPixels
        extra=[int]([int]$b.peakCrowd -gt [int]$a.peakCrowd)
        newGroup=[int]([int]$a.peakCrowd -lt 2 -and [int]$b.peakCrowd -ge 2)
    }
}
$report|Export-Csv "$root/eye-changes.csv" -NoTypeInformation -Encoding ASCII
$report|Measure-Object extra,newGroup -Sum|Select-Object Count,Sum,Property
