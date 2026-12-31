param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
Add-Type -Path "$PSScriptRoot\Review.cs" -ReferencedAssemblies System.Drawing
$rows=foreach($line in Import-Csv "$root\comparison.csv"){
    $dir="$root\$($line.start)-$($line.variant)"
    if(!(Test-Path "$dir\play.frames.gz")){throw "Missing recording in $dir. Use compare.ps1 -Review"}
    [Review]::Inspect($dir,'play',[int[]]@())
    $deaths=@(Import-Csv "$dir\play-events.csv")
    $last=-1;$points=-1;$longest=0;$early=0;$bags=0;$crowd=0;$near=0;$active=$false
    $entered=@{}
    foreach($row in [IO.File]::ReadLines("$dir\play.csv")){
        if($row.StartsWith('frame,')){continue}
        $v=$row.Split(',')
        $t=[int]$v[0]
        if([int]$v[13] -ne $points){
            $points=[int]$v[13];$last=$t;$entered=@{}
        }
        $longest=[Math]::Max($longest,$t-$last)
        if($v[10] -eq 'unseen'){continue}
        if($v[10] -eq 'early_turn'){$early++}
        if($v[10] -eq 'falling_bag'){$bags++}
        if($v[10] -eq 'crowd'){$crowd++}
        if($v[8] -ne 'Emerald'){continue}
        $id=[int]$v[5]
        $distance=[Math]::Abs(20+20*($id%15)-[int]$v[1])+[Math]::Abs(25+18*[Math]::Floor($id/15)-[int]$v[2])
        if($distance -gt 24){continue}
        if(!$entered.ContainsKey($id)){$entered[$id]=$t}
        if($t-$entered[$id] -ge 60){$near++;$entered[$id]=$t}
    }
    [pscustomobject]@{delay=$line.delay;variant=$line.variant;points=$line.points;shots=$line.shots;graves=$deaths.Count;maxStall=$longest;revisits=$near;earlyTicks=$early;bagTicks=$bags;crowdTicks=$crowd}
}
$rows|Export-Csv "$root\review.csv" -NoTypeInformation -Encoding ASCII
$rows|Format-Table -AutoSize
