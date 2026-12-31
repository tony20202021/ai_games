param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\BagTrace.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
[Digger]::TraceBags((Resolve-Path -LiteralPath $Folder).Path)
