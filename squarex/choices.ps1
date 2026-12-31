param(
    [Parameter(Mandatory)][string]$Prefix,
    [ValidateRange(1,100000)][int]$First=2,
    [ValidateRange(1,100000)][int]$Split=9,
    [ValidateRange(2,100000)][int]$Last=13,
    [switch]$AllActions,[switch]$Motion,[Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference='Stop'
if($First -gt $Split -or $Split -ge $Last){throw 'Use separate training and test runs'}
$folder=New-Item -ItemType Directory -Path $Output
$base=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Prefix)
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\ChoiceStudy.cs"
[ChoiceStudy]::Train($base,$First,$Split,$Last,"$PSScriptRoot\results\cycle16\risk.txt",$folder.FullName,[bool]$AllActions,[bool]$Motion)
Get-Content "$folder\metrics.csv"
