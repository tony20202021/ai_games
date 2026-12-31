param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Train,
    [Parameter(Mandatory)][string]$Test,
    [switch]$SkipFolds,[string]$Root
)
$ErrorActionPreference='Stop'
if(!$Root){$Root=Join-Path $PSScriptRoot "runs"}
$dest=(New-Item -ItemType Directory -Path $Folder).FullName
$seen=@{}
$manifest=foreach($part in 'train','test'){
    $names=if($part -eq 'train'){$Train}else{$Test}
    $dir=New-Item -ItemType Directory "$dest\$part"
    foreach($name in $names.Split(',')){
        if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw "Expected a campaign directory name, got $name"}
        $path=Join-Path $Root $name
        $events=@(Import-Csv "$path\progress.csv")
        $last=$events[-1]
        if($last.event -ne 'game-over' -and !($last.event -eq 'clear' -and $last.layout -eq 18295249)){
            throw "Incomplete campaign $name"
        }
        $hash=(Get-FileHash "$path\risk.csv").Hash
        if($seen.ContainsKey($hash)){throw "Repeated campaign $name"}
        $seen[$hash]=$true
        $ends=@($events|Where-Object {$_.layout -ne 15724526 -and ($_.event -like '*retry*' -or $_.event -in 'clear','game-over')})
        $rows=@(Import-Csv "$path\risk.csv")
        $episodes=@($rows|Group-Object episode)
        if($episodes.Count -ne $ends.Count){throw "Missing episode in $name"}
        $lines=[Collections.Generic.List[string]]::new()
        $lines.Add((Get-Content "$path\risk.csv" -First 1))
        $start=-1
        for($i=0;$i -lt $episodes.Count;$i++){
            $end=$ends[$i]
            $expected=if($end.event -eq 'clear'){'win'}else{'loss'}
            $items=$episodes[$i].Group
            $kept=0
            foreach($item in $items){
                if($item.outcome -ne $expected -or [long]$item.frame -le $start -or [long]$item.frame -gt [long]$end.frame){
                    throw "Mismatched event in $name episode $i"
                }
                # The first refresh of a level can show an incomplete board.
                if($item.layout -ne $end.layout){continue}
                $lines.Add(($item.PSObject.Properties.Value -join ','))
                $kept++
            }
            if(!$kept){throw "No matching board in $name episode $i"}
            # Regenerate the three-decision risk window after removing redraws.
            if($expected -eq 'loss'){
                for($j=$lines.Count-[Math]::Min(3,$kept);$j -lt $lines.Count;$j++){
                    $columns=$lines[$j].Split(',')
                    $columns[5]='1'
                    $lines[$j]=$columns -join ','
                }
            }
            $start=[long]$end.frame
            [pscustomobject]@{
                split=$part;campaign=$name;episode=$i;layout=$end.layout;outcome=$expected
                decisions=$kept;discarded=($items.Count-$kept)
            }
        }
        $lines|Set-Content "$dir\$name.csv" -Encoding ASCII
    }
}
$manifest|Export-Csv "$dest\episodes.csv" -Encoding ASCII -NoTypeInformation
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs"
[RiskNet]::Adapt("$PSScriptRoot\results\network",$dest,$dest)
Get-Content "$dest\metrics.csv"
# Evaluate on each complete campaign left out of training in turn.
$files=@(Get-ChildItem "$dest\train" -Filter '*.csv'|Sort-Object Name)
if(!$SkipFolds -and $files.Count -gt 1){
    $folds=foreach($held in $files){
        $training=[RiskNet+Dataset]::new()
        foreach($file in $files){
            if($file.Name -eq $held.Name){continue}
            $data=[RiskNet]::ReadSet($file.FullName,$true,$true)
            $training.X.AddRange($data.X)
            $training.Y.AddRange($data.Y)
        }
        $testSet=[RiskNet]::ReadSet($held.FullName,$false,$true)
        $net=[RiskNet]::Load("$PSScriptRoot\results\network\risk.txt")
        "$($held.BaseName),simulation,"+$net.Evaluate($testSet)
        $net.Train($training,$true)
        "$($held.BaseName),adapted,"+$net.Evaluate($testSet)
    }
    @('held,policy,decisions,positive,brier,log_loss')+@($folds)|Set-Content "$dest\folds.csv" -Encoding ASCII
    Get-Content "$dest\folds.csv"
}
