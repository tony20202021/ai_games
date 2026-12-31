param([Parameter(Mandatory)][string]$Folder,[switch]$Levels,[switch]$Predict,[switch]$Hunt,[ValidateRange(0,1000)][int]$Generations=0,[switch]$Varied,[switch]$Perimeter,[switch]$Reserve,[switch]$Endgame,[switch]$Bonus,[switch]$Openings,[switch]$Neural,[switch]$Extra,[string]$Adapt,[switch]$Audit,[switch]$Finish,[switch]$Prize,[string]$Benchmark,[string]$Joint,[switch]$History,[switch]$SwitchRoutes,[switch]$Robust,[switch]$Horizons,[switch]$BonusSearch,[switch]$AfterPower)
$ErrorActionPreference='Stop'
if($Robust -and !$Joint){throw "Use -Robust with -Joint and -Generations"}
if($Joint){$Joint=(Resolve-Path $Joint).Path;$Varied=$true}
if($Perimeter){$Varied=$true}
if($Varied -and !$Generations){throw 'Use -Varied with -Generations'}
$dir=New-Item -ItemType Directory -Path $Folder
if($Adapt){
    Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs"
    [RiskNet]::Adapt("$PSScriptRoot\results\network",(Resolve-Path $Adapt).Path,$dir.FullName)
    return
}
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Training.cs","$PSScriptRoot\Levels.cs","$PSScriptRoot\Calibration.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
if($AfterPower){[Levels]::AfterPower($PSScriptRoot,$dir.FullName, $(if($Generations){$Generations}else{16}))}
elseif($BonusSearch){[Levels]::BonusSearch($PSScriptRoot,$dir.FullName, $(if($Generations){$Generations}else{16}))}
elseif($Horizons){[Levels]::Horizons($PSScriptRoot,$dir.FullName)}
elseif($SwitchRoutes){[Levels]::SwitchRoutes($PSScriptRoot,$dir.FullName)}
elseif($History){[Levels]::CompareHistory($PSScriptRoot,$dir.FullName)}
elseif($Benchmark){[Levels]::Benchmark($PSScriptRoot,$dir.FullName,(Resolve-Path $Benchmark).Path)}
elseif($Prize){[Levels]::Prize($PSScriptRoot,$dir.FullName)}
elseif($Finish){[Levels]::Finish($PSScriptRoot,$dir.FullName)}
elseif($Audit){[Levels]::Audit($PSScriptRoot,$dir.FullName)}

elseif($Extra){[Levels]::Extra($PSScriptRoot,$dir.FullName)}
elseif($Neural){[Levels]::Neural($PSScriptRoot,$dir.FullName)}
elseif($Openings){[Levels]::Openings($PSScriptRoot,$dir.FullName)}
elseif($Bonus){[Levels]::Bonus($PSScriptRoot,$dir.FullName)}
elseif($Endgame){[Levels]::Endgame($PSScriptRoot,$dir.FullName)}
elseif($Reserve){[Levels]::Reserve($PSScriptRoot,$dir.FullName)}
elseif($Generations){[Levels]::Evolve($PSScriptRoot,$dir.FullName,$Generations,[bool]$Varied,[bool]$Perimeter,$Joint,[bool]$Robust)}
elseif($Levels -or $Predict -or $Hunt){[Levels]::Train($PSScriptRoot,$dir.FullName,[bool]$Predict,[bool]$Hunt)}
else{[Training]::Run($PSScriptRoot,$dir.FullName)}
