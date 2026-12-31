param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile,
      [switch]$TestSide,[ValidateSet('crowd','drop','lead')][string]$Type='crowd')
$ErrorActionPreference='Stop'
if($TestSide){
    $shared="$PSScriptRoot\..\shared"
    Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
}
$report=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run'}
    $root="$PSScriptRoot\runs\$name"
    if(!(Test-Path "$root\play-end.png")){throw "Not finished: $name"}
    foreach($dir in Get-ChildItem "$root\$Type-*" -Directory){
        $case=Import-Csv "$dir\case.csv"
        $tests=@(Import-Csv "$dir\branches.csv")
        if($tests.Count -ne 10){throw "Incomplete case $dir"}
        $options=foreach($g in $tests|Group-Object action,fire){
            $b=$g.Group
            if($b.Count -ne 2 -or $b[0].repeat -eq $b[1].repeat){throw 'Missing repeat'}
            $d='RULD'.IndexOf($b[0].action)
            $deaths=($b|Measure-Object grave -Sum).Sum
            $gain=($b|Measure-Object gain -Sum).Sum
            [pscustomobject]@{action=$b[0].action+$b[0].fire;dir=$d;fire=$b[0].fire;deaths=$deaths;gain=$gain}
        }
        $played=@($options|Where-Object {$_.dir -eq [int]$case.direction -and $_.fire -eq $case.fire})
        if($played.Count -ne 1){throw 'Ambiguous logged action'}
        $original=$played[0]
        $best=$options|Sort-Object deaths,@{Expression='gain';Descending=$true},action|Select-Object -First 1
        $straight=$options|Where-Object {$_.dir -eq [int]$case.motion -and $_.fire -eq '0'}
        $reverse=$options|Where-Object {$_.dir -eq (([int]$case.direction+2)%4) -and $_.fire -eq '0'}
        $pick=$original
        if($TestSide){
            $side=[Digger]::FirstSide("$dir\fork.png",$case.x,$case.y,$case.motion,$case.aim,$case.direction,($case.fire -eq '1'))
            if($side -ne [int]$case.direction){$pick=$options|Where-Object {$_.dir -eq $side -and $_.fire -eq '0'}}
        }
        $checked=$pick
        if($TestSide -and $pick.action -ne $original.action){
            [Digger]::CheckExits=$true
            $guarded=[Digger]::FirstSide("$dir\fork.png",$case.x,$case.y,$case.motion,$case.aim,$case.direction,($case.fire -eq '1'))
            [Digger]::CheckExits=$false
            if($guarded -eq [int]$case.direction){$checked=$original}
        }
        [pscustomobject]@{episode="$name-$($case.frame)";aim=$case.aim;x=$case.x;y=$case.y;motion=$case.motion;chosen=$original.action;deaths=$original.deaths;gain=$original.gain;best=$best.action;minDeaths=$best.deaths;bestGain=$best.gain;forwardDeaths=$straight.deaths;reverseDeaths=$reverse.deaths;pick=$pick.action;pickDeaths=$pick.deaths;pickGain=$pick.gain;guarded=$checked.action;guardedDeaths=$checked.deaths;guardedGain=$checked.gain}
    }
}
$report|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$report|Group-Object aim|ForEach-Object {
    [pscustomobject]@{aim=$_.Name;cases=$_.Count;deaths=($_.Group|Measure-Object deaths -Sum).Sum;avoidable=@($_.Group|Where-Object {$_.minDeaths -lt $_.deaths}).Count}
}|Format-Table -AutoSize
