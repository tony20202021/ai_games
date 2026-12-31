param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Model,
    [string]$Baseline,[switch]$Neural,
    [ValidateRange(1,7)][int[]]$Levels=1..7,
    [ValidateRange(1,100)][int]$Rounds=3,
    [ValidateRange(100,12000)][int]$Frames=8400
)
$ErrorActionPreference='Stop'
if(!$Baseline){$Baseline="$PSScriptRoot\results\watch.csv"}
$root=(New-Item -ItemType Directory -Path $Folder).FullName
Copy-Item -LiteralPath $Baseline -Destination "$root\baseline.csv"
Copy-Item -LiteralPath $Model -Destination "$root\challenger.csv"
$choices=Get-Content "$root\baseline.csv"
$alternative=Get-Content "$root\challenger.csv"
if($choices.Count -ne 8 -or $alternative.Count -ne 8){throw 'Expected seven ordered layouts and a fallback'}
foreach($i in 1..7){
    if($choices[$i].Split(',')[0] -ne $alternative[$i].Split(',')[0]){throw "Layout mismatch at $i"}
}
$results=@()
for($round=1;$round -le $Rounds;$round++){
    foreach($level in $Levels){
        if(Test-Path "$root\STOP"){return}
        $path="$root\round-$round-level-$level"
        $order=if($round%2){'baseline','challenger'}else{'challenger','baseline'}
        $options=@()
        if($Neural){$options+='-Neural'}
        if($round%2 -eq 0){$options+='-Reverse'}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Level $level -Frames $Frames -Folder $path -Model "$root\challenger.csv" -Compare "$root\baseline.csv" @options | Out-Null
        if($LASTEXITCODE){throw "Trial failed in $path"}
        $pair=Import-Csv "$path\pair.csv"
        if($pair.Count -ne 2 -or $pair[0].pink -ne $pair[1].pink){throw "Start mismatch in $path"}
        for($i=0;$i -lt 2;$i++){
            $pair[$i].policy=$order[$i]
            $pair[$i]|Add-Member -NotePropertyName round -NotePropertyValue $round
            $pair[$i]|Add-Member -NotePropertyName neural -NotePropertyValue ([bool]$Neural -and $order[$i] -eq 'challenger')
            $results+=$pair[$i]
        }
        $results|Export-Csv "$root\trials.csv" -NoTypeInformation -Encoding ASCII
        $wins=@($results|Where-Object {$_.level -eq $level -and $_.result -eq 'win'})
        $a=@($wins|Where-Object policy -eq baseline).Count
        $b=@($wins|Where-Object policy -eq challenger).Count
        Write-Output "Level $level after $round pairs, baseline $a challenger $b"
        # Require a positive win margin across at least three paired starts.
        if($Neural){continue}
        $choices[$level]=if($round -ge 3 -and $b -gt $a){$alternative[$level]}else{(Get-Content "$root\baseline.csv")[$level]}
        $choices|Set-Content "$root\candidate.csv" -Encoding ASCII
    }
}
