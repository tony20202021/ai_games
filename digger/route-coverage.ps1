param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile,[switch]$IncludeEndings)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\RouteCoverage.cs","$PSScriptRoot\Review.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$dest=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile)
$writer=[IO.StringWriter]::new()
try{
    $writer.WriteLine('series,run,frame,initial,cells')
    foreach($n in $Runs.Split(',')){
        if($n -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run name'}
        [Digger]::Coverage("$PSScriptRoot\runs\$n",$writer,$IncludeEndings.IsPresent)
    }
    [IO.File]::WriteAllText($dest,$writer.ToString(),[Text.Encoding]::ASCII)
}finally{$writer.Dispose()}
Import-Csv $dest|Group-Object initial,cells|Sort-Object Count -Descending|Select-Object -First 15 Count,Name
