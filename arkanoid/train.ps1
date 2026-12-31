$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Policy.cs"
(New-Object Policy).Train("$PSScriptRoot\teacher.csv","$PSScriptRoot\policy.bin")
