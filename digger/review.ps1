param([switch]$PicturesOnly,[Parameter(Mandatory)][string]$Folder,[string]$Frames,[ValidatePattern('^(play|trial-[0-9]+)$')][string]$Prefix='play')
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Review.cs" -ReferencedAssemblies System.Drawing
$times=if($Frames){$Frames.Split(',')|ForEach-Object {[int]$_}}
if($PicturesOnly){
    if(!$Frames){throw "Specify -Frames"}
    [Review]::Extract((Resolve-Path -LiteralPath $Folder).Path,$Prefix,[int[]]@($times))
    return
}
[Review]::Inspect((Resolve-Path -LiteralPath $Folder).Path,$Prefix,[int[]]@($times))
