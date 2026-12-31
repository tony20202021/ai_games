param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(0,100000)][int]$Rounds=5,
    [ValidateRange(100,12000)][int]$Frames=8400,
    [switch]$Resume
)
$ErrorActionPreference='Stop'
$results="$PSScriptRoot\results"
if($Resume){$root=(Resolve-Path $Folder).Path}
else{
    $root=(New-Item -ItemType Directory -Path $Folder).FullName
    Copy-Item "$results\watch.csv" $root
    Copy-Item "$results\joint16\candidate.csv" "$root\reserve.csv"
    foreach($name in 'cycle16','calibrated'){
        $net=New-Item -ItemType Directory -Path "$root\$name"
        foreach($file in 'risk.txt','strength.txt','by-layout.csv'){
            Copy-Item "$results\$name\$file" $net.FullName
        }
    }
}
$arms='motion','reserveNet','calibrated','reserve','motionNet','finishNet'
$log="$root\matches.csv"
$state=@{}
foreach($level in 6,7){
    foreach($arm in $arms){
        $state["$level/$arm"]=[pscustomobject]@{level=$level;arm=$arm;trials=0;wins=0;baseline=0;gain=0.0;score=0.0}
    }
}
function Add-Observation($entry){
    $s=$state["$($entry.level)/$($entry.arm)"]
    $s.trials++
    $s.wins+=[int]($entry.result -eq 'win')
    $s.baseline+=[int]($entry.previous -eq 'win')
    $s.gain+=[double]::Parse($entry.gain,[cultureinfo]::InvariantCulture)
}
$completed=0
if(Test-Path $log){
    foreach($entry in Import-Csv $log){Add-Observation $entry;$completed++}
}
for($i=$completed;$Rounds -eq 0 -or $i -lt $completed+2*$Rounds;$i++){
    if(Test-Path "$root\STOP"){break}
    $level=6+$i%2
    $round=[int][Math]::Floor($i/2)+1
    $selected=$null
    foreach($arm in $arms){
        $s=$state["$level/$arm"]
        $s.score=if($s.trials){$s.gain/$s.trials+[Math]::Sqrt(2*[Math]::Log($round)/$s.trials)}else{[double]::PositiveInfinity}
        if(!$selected -or $s.score -gt $selected.score){$selected=$s}
    }
    $arm=$selected.arm
    $path="$root\round-$round-level-$level-$arm"
    $options=@()
    if(($selected.trials+$level)%2){$options+='-Reverse'}
    if($arm -like 'motion*'){$options+='-Motion'}
    if($arm -eq 'finishNet'){$options+='-Finish'}
    if($arm -like '*Net'){$options+=@('-NetworkFolder',"$root\cycle16")}
    if($arm -eq 'calibrated'){$options+=@('-NetworkFolder',"$root\calibrated")}
    $model=if($arm -like 'reserve*'){"$root\reserve.csv"}else{"$root\watch.csv"}
    if(!(Test-Path "$path\pair.csv") -or @(Import-Csv "$path\pair.csv").Count -ne 2){
        if(Test-Path $path){Rename-Item -LiteralPath $path -NewName ("partial-"+[guid]::NewGuid().ToString())}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Level $level -Frames $Frames -Folder $path -Model $model -Compare "$root\watch.csv" @options | Out-Null
        if($LASTEXITCODE){throw "Trial failed in $path"}
    }
    $pair=Import-Csv "$path\pair.csv"
    $a=$pair|Where-Object policy -eq candidate
    $b=$pair|Where-Object policy -eq previous
    if($pair.Count -ne 2 -or !$a -or !$b -or $a.pink -ne $b.pink){throw "Unmatched starts $path"}
    $cells=if($level -eq 6){9}else{12}
    # A win dominates partial progress. A timeout counts as a non-win.
    $gain=[int]($a.result -eq 'win')-[int]($b.result -eq 'win')
    if($a.result -ne 'win' -and $b.result -ne 'win'){$gain=0.2*([int]$a.green-[int]$b.green)/$cells}
    $entry=[pscustomobject]@{
        round=$round;level=$level;arm=$arm;pink=$a.pink;first=$pair[0].policy
        result=$a.result;previous=$b.result;green=$a.green;previousGreen=$b.green
        frames=$a.frames;previousFrames=$b.frames;gain=([double]$gain).ToString('R',[cultureinfo]::InvariantCulture)
    }
    $entry|Export-Csv $log -Append -NoTypeInformation -Encoding ASCII
    Add-Observation $entry
    $state.Values|Sort-Object level,arm|Select-Object level,arm,trials,wins,baseline,@{n='meanGain';e={
        if($_.trials){($_.gain/$_.trials).ToString('F5',[cultureinfo]::InvariantCulture)}
    }}|Export-Csv "$root\summary.csv" -NoTypeInformation -Encoding ASCII
    Write-Output "Level $level round $round $arm $($a.result) vs $($b.result)"
}
