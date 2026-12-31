param([string]$Map,[ValidateRange(1,20000)][int]$Count=2000,[int]$Seed=53,[string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
if(!$Folder){$Folder="$PSScriptRoot\runs\scenes-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=New-Item $Folder -ItemType Directory
if($Map){$Map=(Resolve-Path -LiteralPath $Map).Path}
[Digger]::Study($dir.FullName,"$PSScriptRoot\results\policy.txt","$PSScriptRoot\results\scenes.net",$Count,$Seed,[string]$Map)
Write-Output $dir.FullName
