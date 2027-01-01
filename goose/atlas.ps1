param([switch]$Snapshot,[string[]]$Sources,[string]$Output='runs/atlas',[int]$Fuel=45,[int]$Ammo=40,[int]$Shield=40,[int]$Rockets=2,[switch]$Loop)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$folder=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
function Write-AtlasView([string]$Csv,[string]$Stamp,[string]$Supply){
    $data=(Get-Content $Csv -Raw).Trim()
    $page=Get-Content "$PSScriptRoot/atlas.html" -Raw -Encoding UTF8
    $page.Replace('@@CSV@@',$data).Replace('@@TIME@@',$Stamp).Replace('@@LEVELS@@',$Supply)|Set-Content "$folder/index.html" -Encoding UTF8
    if(!$Loop){Write-Output "$folder/index.html"}
}
if($Snapshot){
    New-Item -ItemType Directory -Force $folder|Out-Null
    Write-AtlasView "$PSScriptRoot/results/atlas/map.csv" 'Снимок из репозитория' '45 / 40 / 40 / 2'
    return
}
if(!('BuildAtlas' -as [type])){Add-Type -Path "$PSScriptRoot/BuildAtlas.cs"}
$prev=''
do {
    $files=if($Sources){Get-Item -LiteralPath $Sources}else{Get-ChildItem runs/*-test/charts/*.csv -File}
    if(!$files){throw 'No charts available. Use -Snapshot or run.ps1 -Chart with a route first.'}
    $version=($files|ForEach-Object {"$($_.FullName) $($_.LastWriteTimeUtc.Ticks)"}) -join '|'
    if($version -ne $prev){
        try {
            [BuildAtlas]::Build([string[]]$files.FullName,$folder,$Fuel,$Ammo,$Shield,$Rockets)
            Write-AtlasView "$folder/map.csv" (Get-Date -Format 'yyyy-MM-dd HH:mm') "$Fuel / $Ammo / $Shield / $Rockets"
            $prev=$version
        }catch{
            if(!$Loop){throw}
            $_.Exception.Message|Set-Content "$folder/update-error.txt"
        }
    }
    if($Loop){Start-Sleep -Seconds 90}
}while($Loop -and !(Test-Path "$folder/stop"))
