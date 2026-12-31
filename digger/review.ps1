param([Parameter(Mandatory)][string]$Folder,[string]$Frames,[ValidatePattern('^(play|trial-[0-9]+)$')][string]$Prefix='play')
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Review.cs" -ReferencedAssemblies System.Drawing
$times=if($Frames){$Frames.Split(',')|ForEach-Object {[int]$_}}
[Review]::Inspect((Resolve-Path -LiteralPath $Folder).Path,$Prefix,[int[]]@($times))
