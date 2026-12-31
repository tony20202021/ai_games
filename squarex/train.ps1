param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$dir=New-Item -ItemType Directory -Path $Folder
Add-Type -Path "$PSScriptRoot\..\shared\PolicySearch.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\Training.cs"
[Training]::Run($PSScriptRoot,$dir.FullName)
