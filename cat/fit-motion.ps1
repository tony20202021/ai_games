param([Parameter(Mandatory)][string]$Train,[Parameter(Mandatory)][string]$Test,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$trainPath=(Resolve-Path $Train).Path
$testPath=(Resolve-Path $Test).Path
if($trainPath -eq $testPath){throw 'Use a separate test run'}
Add-Type -Path "$PSScriptRoot\Motion.cs"
$m=[Motion]::new()
$m.Fit($trainPath)
$path=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile)
$m.Save($path)
$m.Load($path)
foreach($steps in 1,3,5){$m.Evaluate($testPath,$steps)}
$m.Benchmark()
