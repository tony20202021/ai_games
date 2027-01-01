param([Parameter(Mandatory)][string]$Folder,[ValidateRange(0,20)][int]$Examples=0)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$stages=Import-Csv "$root\stages.csv"|Group-Object run -AsHashTable -AsString
$tracks=@{};$cachedRun="";$actions=$null
if(Test-Path "$root/bag-traces.csv"){
    foreach($trace in Import-Csv "$root/bag-traces.csv"){
        $tracks.Add("$($trace.run)/$($trace.grave)",$trace)
    }
}
$report=foreach($e in Import-Csv "$root\incidents.csv"){
    $t=[int]$e.grave
    $stage=@($stages[$e.run]|Where-Object {$t -ge [int]$_.start -and $t -lt ([int]$_.start+[int]$_.duration)})
    if($stage.Count -ne 1){throw "Missing or ambiguous stage at $($e.run) $t"}
    $flags=@()
    if([int]$e.repeatCount -gt 0){$flags+='repeat'}
    $evidence='none';$arrival=-1;$arrivalDx=-1;$arrivalDy=-1;$late=0;$seenAt=-1
    if([int]$e.bagAt -ge 0){
        $flags+='bag'
        $trace=$tracks["$($e.run)/$t"]
        $evidence='untracked'
        if($trace){
            if($trace.bagAt -ne $e.bagAt -or $trace.x -ne $e.x -or $trace.y -ne $e.y){throw "Stale bag trace at $t"}
            $arrival=[int]$trace.arrival
            if($arrival -lt 0){$evidence='no_arrival'}
            # lastControl is the end of a reporting window, not the instant of death.
            else{
                if($cachedRun -ne $e.run){
                    $cachedRun=$e.run
                    $actions=[IO.File]::ReadAllLines("$root/$cachedRun/play.csv")
                }
                $a=$actions[1+[int]($arrival/3)].Split(',')
                if([int]$a[0] -ne $arrival){throw "Missing arrival at $arrival"}
                $late=[int]($arrival -gt [int]$e.lastControl)
                $evidence='player_unseen'
                # Record occlusions separately. Never treat a previous position as observed contact.
                for($p=$arrival;$p -ge [Math]::Max([int]$stage[0].start,$arrival-12);$p-=3){
                    $seen=$actions[1+[int]($p/3)].Split(',')
                    if([int]$seen[1] -ge 0 -and [int]$seen[2] -ge 0){$seenAt=$p;break}
                }
                if([int]$a[1] -ge 0 -and [int]$a[2] -ge 0){
                    # The stripe tracker follows the column nearest the grave.
                    $cx=20*[Math]::Max(1,[Math]::Min(15,[int][Math]::Floor(([int]$e.x+10)/20)))
                    $arrivalDx=[Math]::Abs([int]$a[1]-$cx)
                    $arrivalDy=[Math]::Abs([int]$a[2]-[int]$e.y)
                    $evidence=if($arrivalDx -gt 15 -or $arrivalDy -gt 18){'player_away'}else{'possible_contact'}
                }
            }
        }
    }
    if([int]$e.nearGemTicks -ge 24){$flags+='gem'}
    if([int]$e.peakCrowd -ge 2){$flags+='crowd'}
    if([int]$e.reversals -ge 3){$flags+='turns'}
    if($e.reason -like 'route_*'){$flags+='route'}
    if(!$flags.Count){$flags+='other'}
    $sample=@(-120,-90,-69,-54,-39,0|ForEach-Object {$t+$_}|Where-Object {$_ -ge 0})
    [pscustomobject]@{run=$e.run;game=$stage[0].game;stage=$stage[0].stage;grave=$t;x=$e.x;y=$e.y;flags=$flags -join '+';repeatCount=[int]$e.repeatCount;target=$e.target;aim=$e.aim;reason=$e.reason;bagEvidence=$evidence;bagArrival=$arrival;arrivalDx=$arrivalDx;arrivalDy=$arrivalDy;lateArrival=$late;playerSeenAt=$seenAt;frames=$sample -join ','}
}
$report|Export-Csv "$root\triage.csv" -NoTypeInformation -Encoding ASCII
if($Examples -gt 0){
    Add-Type -Path "$PSScriptRoot\Review.cs" -ReferencedAssemblies System.Drawing
    $top=foreach($flag in 'repeat','bag','gem','crowd','turns','route','other'){
        $report|Where-Object {$flag -in $_.flags.Split('+')}|Sort-Object @{Expression='repeatCount';Descending=$true},grave|Select-Object -First $Examples
    }
    foreach($group in $top|Group-Object run){
        $frames=@($group.Group|ForEach-Object {$_.frames.Split(',')}|Sort-Object -Unique)
        [Review]::Extract("$root\$($group.Name)",'play',[int[]]$frames)
    }
}
$report|Group-Object flags|Sort-Object Count -Descending|Select-Object Count,Name
