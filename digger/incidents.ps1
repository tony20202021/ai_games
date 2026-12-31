param([int]$DropStart=-1,[int]$DropEnd=-1,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Incidents.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
if($DropStart -ge 0){
    if($DropStart%3 -or $DropEnd%3 -or $DropEnd -lt $DropStart){throw 'Specify start and end as multiples of three'}
    [Digger]::AuditDrop((Resolve-Path -LiteralPath $Folder).Path,$DropStart,$DropEnd)
    return
}
[Digger]::IncidentLog((Resolve-Path -LiteralPath $Folder).Path)
