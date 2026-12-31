param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$out=New-Item -ItemType Directory -Path $Output
$rows=Import-Csv "$root\matches.csv"
$episodes=foreach($g in ($rows|Where-Object {[int]$_.cycle -le 50}|Group-Object cycle,level)){
    $r=$g.Group[0]
    if($g.Count -ne 2 -or $g.Group.result -contains 'limit' -or $r.pink -ne $g.Group[1].pink){throw "Invalid pair $($g.Name)"}
    $r.cycle,$r.level,$r.pink,[int]($r.policy -ne 'previous') -join ','
}
$episodes|Set-Content "$out\episodes.csv" -Encoding ASCII
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Levels.cs","$PSScriptRoot\Calibration.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
[Levels]::Calibrate($PSScriptRoot,$out.FullName,$root)
$starts=@(
    foreach($g in (Import-Csv "$PSScriptRoot\results\joint16\dosbox.csv"|Group-Object pair)){
        $a=$g.Group|Where-Object policy -eq candidate
        $b=$g.Group|Where-Object policy -eq previous
        $a.level,$a.pink,$b.result,$a.result -join ','
    }
    foreach($r in (Import-Csv "$PSScriptRoot\results\strategy24\matches.csv"|Where-Object arm -eq 'reserveNet')){
        $r.level,$r.pink,$r.previous,$r.result -join ','
    }
)
$starts|Set-Content "$out\starts.csv" -Encoding ASCII
[Levels]::ValidateDomain($PSScriptRoot,$out.FullName)
Get-Content "$out\fit.csv","$out\comparison.csv"
