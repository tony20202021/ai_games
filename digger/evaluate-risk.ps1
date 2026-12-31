param([Parameter(Mandatory)][string]$Model,[Parameter(Mandatory)][string]$Data,
    [Parameter(Mandatory)][string]$OutputFile,[ValidateRange(0,1)][double]$Margin=0.18)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Risk.cs","$PSScriptRoot\..\shared\ActionValues.cs"
[Risk]::Evaluate((Resolve-Path $Model).Path,(Resolve-Path $Data).Path,$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile),$Margin)
