$shared="$PSScriptRoot/../shared"
. "$shared/core.ps1"
Add-Type -Path "$shared/Core.cs","$shared/FrameWindow.cs","$PSScriptRoot/Goose.cs","$PSScriptRoot/Resources.cs","$PSScriptRoot/Route.cs","$PSScriptRoot/Bridge.cs","$PSScriptRoot/Atlas.cs","$PSScriptRoot/Section.cs","$PSScriptRoot/Teacher.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Initialize-GameCore
$local="$PSScriptRoot/local"
New-Item -ItemType Directory -Force "$local/game","$PSScriptRoot/runs"|Out-Null
foreach($name in 'GOOSE.EXE','HISCORES','BIRD1.X','BIRD2.X','BLOX.X','INTRO.X','NEWBIRD.X','PODZ1.X'){
    if(!(Test-Path "$local/game/$name")){Copy-Item -LiteralPath "C:/games/goose/$name" -Destination "$local/game"}
}
