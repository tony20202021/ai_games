param([switch]$Pixels,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
if($Pixels -and !("Review" -as [type])){Add-Type -Path "$PSScriptRoot/Review.cs" -ReferencedAssemblies System.Drawing}
# Compare logged observations before the commands from the same frame.
# Equal columns do not guarantee identical pixels or emulator state.
$report=foreach($group in Import-Csv "$root/comparison.csv"|Group-Object start){
    $start=$group.Name
    if(($group.Group.variant|Sort-Object) -join ',' -ne 'candidate,rules'){throw 'Expected paired games'}
    $a=[IO.File]::ReadAllLines("$root/$start-rules/play.csv")
    $b=[IO.File]::ReadAllLines("$root/$start-candidate/play.csv")
    if($a.Count -ne $b.Count -or $a.Count -ne 1+[int]$group.Group[0].frames/3){throw "Incomplete pair $start"}
    $obs=-1;$cmd=-1;$straight=-1;$reason='';$rule='';$change=''
    for($i=1;$i -lt $a.Count;$i++){
        if($straight -lt 0 -and $b[$i].Contains(',finish_straight,')){$straight=($i-1)*3}
        if($a[$i] -eq $b[$i] -or ($cmd -ge 0 -and $obs -ge 0)){continue}
        $r=$a[$i].Split(',');$c=$b[$i].Split(',')
        $t=($i-1)*3
        if([int]$r[0] -ne $t -or [int]$c[0] -ne $t){throw 'Timestamp mismatch'}
        if($obs -lt 0 -and ($r[1,2,3,4,11,12,13] -join ',') -ne ($c[1,2,3,4,11,12,13] -join ',')){$obs=$t}
        if($cmd -lt 0 -and ($r[6] -ne $c[6] -or $r[7] -ne $c[7])){
            $cmd=$t;$reason=$c[10];$rule=$r[10];$change="$($r[6])/$($r[7])>$($c[6])/$($c[7])"
        }
    }
    $order=if($obs -ge 0 -and ($cmd -lt 0 -or $obs -le $cmd)){'observation'}elseif($cmd -ge 0){'action'}else{'equal'}
    $pixelTick=-1
    if($Pixels){
        $pixelTick=[Review]::FirstImageDifference("$root/$start-rules/play.frames.gz","$root/$start-candidate/play.frames.gz",[int]$group.Group[0].frames)
        if($pixelTick -ge 0 -and ($cmd -lt 0 -or $pixelTick -le $cmd)){$order='observation'}
    }
    [pscustomobject]@{start=$start;first=$order;pixelsChecked=[int]$Pixels.IsPresent;firstPixel=$pixelTick;observation=$obs;command=$cmd;rules=$rule;candidate=$reason;change=$change;firstStraight=$straight}
}
$report|Export-Csv "$root/prefix.csv" -NoTypeInformation -Encoding ASCII
$report|Format-Table -AutoSize
