param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $Folder).Path
$shared="$PSScriptRoot/../shared"
Add-Type -Path "$shared/Core.cs","$shared/FrameWindow.cs","$PSScriptRoot/Digger.cs","$PSScriptRoot/Scenes.cs","$PSScriptRoot/Strategy.cs","$PSScriptRoot/ShotReview.cs","$shared/ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$log=[IO.StreamWriter]::new("$root/shots.csv",$false)
try{
    $log.WriteLine('run,frame,x,y,direction,motion,kind,held,gems,gain60,grave120')
    foreach($game in Import-Csv "$root/comparison.csv"){
        [Digger]::CheckShots("$root/$($game.start)-$($game.variant)",$log)
    }
}finally{$log.Dispose()}
Import-Csv "$root/shots.csv"|Group-Object kind|ForEach-Object {
    [pscustomobject]@{kind=$_.Name;total=$_.Count;grave=@($_.Group|Where-Object {[int]$_.grave120 -gt 0}).Count;gain250=@($_.Group|Where-Object {[int]$_.gain60 -ge 250}).Count}
}
