param([ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$Name='labelStudy',[int[]]$Delays=@(0,45,63,94),[int]$Frames=11400)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$batch=(New-Item -ItemType Directory "runs/$Name").FullName
foreach($delay in $Delays){
    foreach($mode in 'control','fuel','shield','both'){
        if((Test-Path "$batch/stop") -or (Get-PSDrive C).Free -lt 20GB){return}
        $series="$Name-$mode-$delay"
        $options=@('-Map','routes/level1.csv','-Delay',$delay,'-Series',$series,'-Frames',$Frames,'-Quiet','-Labels','-Policy','320,320,200,320,320,320,320,3,80')
        if($mode -in 'fuel','both'){$options+='-FreezeFuel'}
        if($mode -in 'shield','both'){$options+='-FreezeShield'}
        $ErrorActionPreference='Continue'
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File run.ps1 @options 2> "$batch/$series.log"
        $exitCode=$LASTEXITCODE
        $ErrorActionPreference='Stop'
        if($exitCode -or !(Test-Path "runs/$series/result.csv")){throw "Failed label run $series"}
        $a=@(Import-Csv "runs/$series/labels.csv")
        $ok=@($a|Where-Object {[int]$_.offset -gt 0})
        if(!$ok.Count){throw "No paired observations for $series"}
        $r=Import-Csv "runs/$series/result.csv"
        [pscustomobject]@{series=$series;mode=$mode;delay=$delay;stage=$r.stage;gems=$r.gems;reserve=$r.lives;samples=$a.Count;paired=$ok.Count;minFuel=($ok|Measure-Object fuel -Minimum).Minimum;minShield=($ok|Measure-Object shield -Minimum).Minimum;maskMatches=@($ok|Where-Object {$_.rawMask -eq $_.mask}).Count;levelMatches=@($ok|Where-Object {$_.rawLevel -eq $_.stage}).Count}|Export-Csv "$batch/history.csv" -NoTypeInformation -Append -Encoding ASCII
    }
}
