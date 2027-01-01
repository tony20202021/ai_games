$ErrorActionPreference='Stop'
foreach($script in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.ps1'){
    $issues=$tokens=$null
    [void][Management.Automation.Language.Parser]::ParseFile($script.FullName,[ref]$tokens,[ref]$issues)
    if($issues.Count){throw "$script $($issues[0].Message)"}
}
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\ActionValues.cs","$shared\FrameWindow.cs","$PSScriptRoot\Frog.cs","$PSScriptRoot\River.cs","$PSScriptRoot\Fit.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$check=New-Item -ItemType Directory -Force "$PSScriptRoot/runs/checks"
$files=10,24,38,52|ForEach-Object {"$PSScriptRoot/results/takeoff-$_.csv"}
[Frog]::Fit([string[]]$files,"$check/river1.net",84,12)
if((Get-FileHash "$check/river1.net").Hash -ne (Get-FileHash "$PSScriptRoot/results/river1.net").Hash){throw 'Network reproduction failed'}
$allFiles=Get-Content "$PSScriptRoot/results/river3-sources.txt"|Sort-Object -Unique|ForEach-Object {"$PSScriptRoot/results/$_.csv"}
[Frog]::Fit([string[]]$allFiles,"$check/river3.net",87,12)
if((Get-FileHash "$check/river3.net").Hash -ne (Get-FileHash "$PSScriptRoot/results/river3.net").Hash){throw 'river3 reproduction failed'}
$attempts=@(& "$PSScriptRoot/analyze.ps1" -Logs "$PSScriptRoot/results/first-clear.csv")
if(@($attempts|Where-Object result -eq 'board').Count -ne 1 -or !($attempts|Where-Object stage -eq 2)){throw 'Stage boundary'}
$traffic=Import-Csv "$PSScriptRoot/results/traffic.csv"
if(@($traffic|Where-Object {$_.test -eq 'flow' -and $_.attempts -eq 1 -and $_.ok -eq 1}).Count -ne 6){throw 'Traffic results'}
foreach($n in 13,21){
    $sources=Get-Content "$PSScriptRoot/results/steady-$n-sources.txt"|Sort-Object -Unique|ForEach-Object {"$PSScriptRoot/results/$_.csv"}
    [Frog]::Fit([string[]]$sources,"$check/steady-$n.net",(84+$n),12)
    if((Get-FileHash "$check/steady-$n.net").Hash -ne (Get-FileHash "$PSScriptRoot/results/steady-$n.net").Hash){throw "steady-$n reproduction failed"}
}
'Frogger checks passed'
