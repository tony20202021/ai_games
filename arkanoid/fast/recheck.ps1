param([Parameter(Mandatory)][string]$Model,[Parameter(Mandatory)][string[]]$Folders)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\strategy\ShotPolicy.cs"
$weights=(Resolve-Path $Model).Path
foreach ($dir in $Folders) {
    $controls=@(Import-Csv "$dir\contacts.csv" | Where-Object Phase -eq candidate)
    foreach ($row in $controls) {
        $shot=[ShotPolicy]::new($weights,$false,[int]$row.Seed)
        # Only the offset is compared. Paddle width affects movement after that choice.
        $null=$shot.Steer(0,0,$row.X,$row.Y,[double]$row.VX,[double]$row.VY,$row.Paddle,48,$row.Target,$row.Layout,$true)
        if ($shot.Decisions -ne 1) {throw "Invalid logged contact $dir $($row.Seed)"}
        [pscustomobject]@{
            Batch=Split-Path $dir -Leaf
            Seed=$row.Seed
            Recorded=[int]$row.Offset
            Predicted=$shot.Offset
            Changed=$shot.Offset -ne [int]$row.Offset
        }
    }
}
