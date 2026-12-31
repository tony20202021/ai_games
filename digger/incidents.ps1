param([switch]$AuditMine,[int]$ShotStart=-1,[int]$ShotEnd=-1,[switch]$AuditTargets,[switch]$DetectHobbins,[int]$EyesEnd=-1,[int]$DropStart=-1,[int]$DropEnd=-1,[Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Incidents.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
if($AuditMine){[Digger]::AuditMine((Resolve-Path -LiteralPath $Folder).Path);return}
if($ShotStart -ge 0 -or $ShotEnd -ge 0){
    if($ShotStart -lt 0 -or $ShotStart%3 -or $ShotEnd%3 -or $ShotEnd -lt $ShotStart){throw "Specify a valid ShotStart and ShotEnd"}
    [Digger]::AuditShot((Resolve-Path -LiteralPath $Folder).Path,$ShotStart,$ShotEnd)
    return
}
if($AuditTargets){
    [Digger]::DetectHobbins=$true
    $root=(Resolve-Path -LiteralPath $Folder).Path
    $rows=foreach($game in Import-Csv "$root/stages.csv"|Group-Object run){
        $starts=@($game.Group|Where-Object {[int]$_.initial -ge 10}|ForEach-Object {[int]$_.start}|Sort-Object)
        if(!$starts.Count){continue}
        $path=Join-Path $root $game.Name
        [Digger]::AuditTargets($path,[int[]]$starts)
        foreach($row in Import-Csv "$path/outside.csv"){
            $row|Add-Member -NotePropertyName run -NotePropertyValue $game.Name -PassThru
        }
    }
    $rows|Export-Csv "$root/outside.csv" -NoTypeInformation -Encoding ASCII
    return
}
if($EyesEnd -ge 0){
    if($EyesEnd%3){throw 'Use a multiple of three for EyesEnd'}
    [Digger]::AuditEyes((Resolve-Path -LiteralPath $Folder).Path,$EyesEnd)
    return
}
[Digger]::DetectHobbins=[bool]$DetectHobbins
if($DropStart -ge 0){
    if($DropStart%3 -or $DropEnd%3 -or $DropEnd -lt $DropStart){throw 'Specify start and end as multiples of three'}
    [Digger]::AuditDrop((Resolve-Path -LiteralPath $Folder).Path,$DropStart,$DropEnd)
    return
}
[Digger]::IncidentLog((Resolve-Path -LiteralPath $Folder).Path)
