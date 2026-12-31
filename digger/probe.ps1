param([Parameter(Mandatory)][string]$Log,[Parameter(Mandatory)][int]$At,
      [ValidateRange(15,360)][int]$Length=120,[ValidateRange(1,20)][int]$Repeats=2,
      [ValidateRange(0,600)][int]$Delay=0,[string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
if(!(Test-Path "$local\game\DIGGER.COM")){throw 'Run Digger once before replaying recorded commands'}
if(!$Folder){$Folder="$PSScriptRoot\runs\fork-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=New-Item $Folder -ItemType Directory
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Probe.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
[Digger]::Probe($local,$dir.FullName,(Resolve-Path $Log).Path,$At,$Delay,$Length,$Repeats)
Get-Content "$dir\branches.csv"
