param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(0,100000)][int]$Games=1,
    [ValidateRange(1,100)][int]$Window=8,
    [string]$Seed='campaign16,campaign24,campaignMix,fresh24,freshWatch,neuralRetry24,debugCampaign1',
    [string]$Test='split75A',
    [switch]$Resume
)
$ErrorActionPreference='Stop'
if(!$Resume){
    $root=(New-Item -ItemType Directory $Folder).FullName
    foreach($name in ($Seed+','+$Test).Split(',')){
        if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw "Invalid campaign name $name"}
        $dir=New-Item -ItemType Directory "$root\$name"
        $src="$PSScriptRoot\runs\$name"
        if(!(Test-Path "$src\risk.csv")){
            $src=if($name -eq 'debugCampaign1'){"$PSScriptRoot\results\unlimited"}else{"$PSScriptRoot\results\campaignNet\sessions\$name"}
        }
        foreach($file in 'progress.csv','risk.csv'){
            Copy-Item "$src\$file" $dir.FullName
        }
    }
    [pscustomobject]@{seed=$Seed;test=$Test;window=$Window}|Export-Csv "$root\settings.csv" -NoTypeInformation -Encoding ASCII
}else{
    $root=(Resolve-Path $Folder).Path
    $cfg=Import-Csv "$root\settings.csv"
    $Seed=$cfg.seed
    $Test=$cfg.test
    $Window=[int]$cfg.window
}
$log="$root\history.csv"
$first=1
if(Test-Path $log){$first=[int]((Import-Csv $log|Select-Object -Last 1).game)+1}
for($i=$first;$Games -eq 0 -or $i -lt $first+$Games;$i++){
    if(Test-Path "$root\STOP"){break}
    $fit="$root\fit-$i"
    $inputs=$Seed
    for($j=[Math]::Max(1,$i-$Window);$j -lt $i;$j++){$inputs+=",game-$j"}
    if(!(Test-Path "$fit\metrics.csv")){
        if(Test-Path $fit){Rename-Item -LiteralPath $fit -NewName ('incomplete-'+[guid]::NewGuid().ToString())}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\train-campaign.ps1" -Root $root -Train $inputs -Test $Test -Folder $fit -SkipFolds
        if($LASTEXITCODE){throw "Fit failed for game $i"}
    }
    if(Test-Path "$root\STOP"){break}
    $path="$root\game-$i"
    if(!(Test-Path "$path\end.png")){
        if(Test-Path $path){Rename-Item -LiteralPath $path -NewName ('interrupted-'+[guid]::NewGuid().ToString())}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Unlimited -Campaign -Compact -Fresh -Folder $path -NetworkFolder $fit -BonusModel "$PSScriptRoot\results\bonusSearch\bonus.csv" | Out-Null
        if($LASTEXITCODE){throw "Campaign $i failed"}
    }
    $events=@(Import-Csv "$path\progress.csv")
    $last=$events[-1]
    if($last.layout -ne '18295249' -or $last.event -ne 'clear'){throw "No level 7 clear in $path"}
    $retries=@($events|Where-Object event -like 'debug-retry*')
    $losses=@(Import-Csv "$path\risk.csv"|Where-Object outcome -eq loss|Group-Object episode)
    if($losses.Count -ne $retries.Count){throw "Loss trace mismatch in game $i"}
    $metric=Import-Csv "$fit\metrics.csv"|Where-Object policy -eq adapted
    $result=[pscustomobject]@{
        game=$i;frames=$last.frame;cubes=$last.reserves;retries=$retries.Count
        retries6=@($retries|Where-Object layout -eq 4543812).Count
        retries7=@($retries|Where-Object layout -eq 18295249).Count
        testBrier=$metric.brier;testLogLoss=$metric.log_loss
    }
    $result|Export-Csv $log -NoTypeInformation -Append -Encoding ASCII
    Write-Output "Campaign $i cleared after $($retries.Count) retries"
}
