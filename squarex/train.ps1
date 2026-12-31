param([Parameter(Mandatory)][string]$Folder,[switch]$Levels)
$ErrorActionPreference='Stop'
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Training.cs","$PSScriptRoot\Levels.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
if($Levels){[Levels]::Train($PSScriptRoot,$dir.FullName)}
else{[Training]::Run($PSScriptRoot,$dir.FullName)}
