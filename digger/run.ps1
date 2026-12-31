param([ValidateRange(0,600)][int]$Delay=0,[switch]$Direct,[switch]$Neural,[switch]$Watch,[ValidateRange(1,1000000)][int]$Frames=2200,[ValidateRange(0,200)][int]$Trials=0,[int]$Seed=391,[string]$Folder,[string]$Policy)
$ErrorActionPreference='Stop'
if($Watch -and $Trials){throw 'Choose training or watch mode'}
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
$game="$local\game"
New-Item -ItemType Directory -Force $game|Out-Null
if(!(Test-Path "$game\DIGGER.COM")){
    Copy-Item -LiteralPath 'C:\games\Digger\DIGGER.COM' -Destination $game
}
if(!$Folder){$Folder="$PSScriptRoot\runs\$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=if($Watch){Get-Item $local}else{New-Item -ItemType Directory $Folder}
if(!$Policy){$Policy=if($Direct){"$PSScriptRoot\results\policy.txt"}else{"$PSScriptRoot\results\baseline.plan"}}
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
$model=if($Neural){"$PSScriptRoot\results\scenes.net"}else{""}
[Digger]::Run($local,$dir.FullName,[bool]$Watch,$Frames,$Trials,$Seed,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Policy),$model,(!$Direct),$Delay)
