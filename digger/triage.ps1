param([Parameter(Mandatory)][string]$Folder,[ValidateRange(0,20)][int]$Examples=0)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$stages=Import-Csv "$root\stages.csv"|Group-Object run -AsHashTable -AsString
$report=foreach($e in Import-Csv "$root\incidents.csv"){
    $t=[int]$e.grave
    $stage=@($stages[$e.run]|Where-Object {$t -ge [int]$_.start -and $t -lt ([int]$_.start+[int]$_.duration)})
    if($stage.Count -ne 1){throw "Missing or ambiguous stage at $($e.run) $t"}
    $flags=@()
    if([int]$e.repeatCount -gt 0){$flags+='repeat'}
    if([int]$e.bagAt -ge 0){$flags+='bag'}
    if([int]$e.nearGemTicks -ge 24){$flags+='gem'}
    if([int]$e.peakCrowd -ge 2){$flags+='crowd'}
    if([int]$e.reversals -ge 3){$flags+='turns'}
    if($e.reason -like 'route_*'){$flags+='route'}
    if(!$flags.Count){$flags+='other'}
    $sample=@(-120,-90,-69,-54,-39,0|ForEach-Object {$t+$_}|Where-Object {$_ -ge 0})
    [pscustomobject]@{run=$e.run;stage=$stage[0].stage;grave=$t;x=$e.x;y=$e.y;flags=$flags -join '+';repeatCount=[int]$e.repeatCount;target=$e.target;aim=$e.aim;reason=$e.reason;frames=$sample -join ','}
}
$report|Export-Csv "$root\triage.csv" -NoTypeInformation -Encoding ASCII
if($Examples -gt 0){
    Add-Type -Path "$PSScriptRoot\Review.cs" -ReferencedAssemblies System.Drawing
    $top=foreach($flag in 'repeat','bag','gem','crowd','turns','route','other'){
        $report|Where-Object {$flag -in $_.flags.Split('+')}|Sort-Object @{Expression='repeatCount';Descending=$true},grave|Select-Object -First $Examples
    }
    foreach($group in $top|Group-Object run){
        $frames=@($group.Group|ForEach-Object {$_.frames.Split(',')}|Sort-Object -Unique)
        [Review]::Inspect("$root\$($group.Name)",'play',[int[]]$frames)
    }
}
$report|Group-Object flags|Sort-Object Count -Descending|Select-Object Count,Name
