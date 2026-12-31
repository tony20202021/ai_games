param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Risk.cs","$PSScriptRoot\Probe.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs","$PSScriptRoot\GemReview.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$log=[IO.StreamWriter]::new("$root\gem-visits.csv",$false)
try{
    $log.WriteLine('run,target,start,closest,distance,away,back,changes,reason,gain')
    foreach($game in Get-ChildItem $root -Directory){
        if(Test-Path "$($game.FullName)\play.frames.gz"){[Digger]::CheckGems($game.FullName,$log)}
    }
}finally{$log.Dispose()}
Import-Csv "$root\gem-visits.csv"|Group-Object reason|Select-Object Count,Name
