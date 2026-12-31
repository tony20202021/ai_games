$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$PSScriptRoot\Checks.cs","$PSScriptRoot\Risk.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
[Digger]::Checks($PSScriptRoot)
$rows=Import-Csv "$PSScriptRoot\results\scenes.csv"
if($rows.Count -ne 400 -or @($rows|Where-Object {$_.correct.Contains($_.network)}).Count -ne 388){throw 'Unexpected test results'}
'Scene results passed'
