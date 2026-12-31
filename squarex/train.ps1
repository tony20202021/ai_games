param([Parameter(Mandatory)][string]$Folder,[switch]$Levels,[switch]$Predict,[switch]$Hunt,[ValidateRange(0,1000)][int]$Generations=0)
$ErrorActionPreference='Stop'
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Training.cs","$PSScriptRoot\Levels.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
if($Generations){[Levels]::Evolve($PSScriptRoot,$dir.FullName,$Generations)}
elseif($Levels -or $Predict -or $Hunt){[Levels]::Train($PSScriptRoot,$dir.FullName,[bool]$Predict,[bool]$Hunt)}
else{[Training]::Run($PSScriptRoot,$dir.FullName)}
