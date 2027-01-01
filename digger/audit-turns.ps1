param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile,
    [string]$Model)
if(!$Model){$Model="$PSScriptRoot/results/keysCrowd.net"}
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot/../shared"
Add-Type -Path "$shared/Core.cs","$shared/FrameWindow.cs","$PSScriptRoot/Digger.cs","$PSScriptRoot/Strategy.cs","$PSScriptRoot/Scenes.cs","$PSScriptRoot/TurnAudit.cs","$PSScriptRoot/Risk.cs","$shared/ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$predict=[Risk]::FromFile((Resolve-Path $Model).Path)
$writer=[IO.StringWriter]::new()
$writer.WriteLine('position,projected,direction,origin,turn,staticDistance,projectedDistance,value')
foreach($run in $Runs.Split(',')){
    if($run -notmatch '^[A-Za-z0-9_-]+$'){throw 'Invalid run'}
    foreach($d in Get-ChildItem "$PSScriptRoot/runs/$run" -Directory -Filter 'crowd-*'){
        $id="$run/"+$d.Name.Substring(6)
        if(![Digger]::ScoreTurn($d.FullName,$id,$predict,$writer)){Write-Warning "Could not reconstruct $id"}
    }
}
$writer.ToString().TrimEnd()|Set-Content -LiteralPath $OutputFile -Encoding ASCII
$writer.Dispose()
