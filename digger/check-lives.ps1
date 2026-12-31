param([switch]$Original,[ValidateRange(100,30000)][int]$Frames=9000,[string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
. "$shared\core.ps1"
$version=if($Original){'DIGGER.COM.old'}else{'DIGGER.COM'}
if(!$Folder){$Folder="$PSScriptRoot\runs\lives-$version-$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=New-Item $Folder -ItemType Directory
$root=$dir.FullName
New-Item "$root\game" -ItemType Directory|Out-Null
Copy-Item -LiteralPath "C:\games\Digger\$version" -Destination "$root\game\DIGGER.COM"
(Get-FileHash "$root\game\DIGGER.COM").Hash|Set-Content "$root\hash.txt" -Encoding ASCII
Add-Type -Path "$shared\Core.cs","$PSScriptRoot\Lives.cs" -ReferencedAssemblies System.Drawing
Initialize-GameCore
[LifeCheck]::Run($root,$Frames)
