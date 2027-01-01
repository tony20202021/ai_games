param([switch]$Watch,[ValidateRange(1,1000000)][int]$Frames=3600,[ValidateRange(0,2000)][int]$Delay=0,[string]$Game='C:\games\frogger\FROGGER.COM')
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Frog.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
$local="$PSScriptRoot\local"
$dir="$PSScriptRoot\runs\trial-$Delay"
New-Item -ItemType Directory -Force "$local\game",$dir|Out-Null
if(!(Test-Path "$local\game\FROGGER.COM")){
    Copy-Item -LiteralPath $Game -Destination "$local\game\FROGGER.COM"
}
[Frog]::Run($local,$dir,[bool]$Watch,$Frames,$Delay)
