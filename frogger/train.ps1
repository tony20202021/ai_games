param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile,
      [int]$Seed=84,[ValidateRange(1,500)][int]$Epochs=12)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\ActionValues.cs","$shared\FrameWindow.cs","$PSScriptRoot\Frog.cs","$PSScriptRoot\River.cs","$PSScriptRoot\Fit.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$paths=foreach($name in ($Runs.Split(',')|Sort-Object -Unique)){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw "Expected local run name"}
    if(!(Test-Path "$PSScriptRoot/runs/$name/end.png")){throw "Not a finished run $name"}
    (Resolve-Path "$PSScriptRoot/runs/$name/samples.csv").Path
}
[Frog]::Fit([string[]]$paths,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile),$Seed,$Epochs)
