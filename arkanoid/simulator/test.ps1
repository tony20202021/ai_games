$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\World.cs","$PSScriptRoot\..\Tracker.cs" -ReferencedAssemblies System.Drawing
$s=Get-Content "$PSScriptRoot\staircase.json" -Raw|ConvertFrom-Json
$map=$s.rows -join ''
$world=[PracticeWorld]::new($map,400,282,85,-340,376,$false)
$pixels=New-Object 'int[]' (640*400)
$world.Render($pixels)
if ($world.Remaining -ne 66) {throw 'Expected 66 bricks'}
1..25 |ForEach-Object {$world.Advance(0,0.01)}
if ($world.Removed -ne 1 -or $world.VY -lt 0 -or $world.Cells[142]) {throw 'Right edge brick'}
$world=[PracticeWorld]::new($map,84,310,-210,155,205,$false)
$world.Advance(0,0.02)
if ($world.VX -le 0) {throw 'Left boundary'}
$world=[PracticeWorld]::new($map,211,344,10,305,204,$false)
$world.Advance(0,0.02)
if ($world.Hits -ne 1 -or $world.VY -gt 0) {throw 'Paddle'}
$world=[PracticeWorld]::new($map,211,344,10,305,375,$false)
$world.Advance(0,0.06)
if (!$world.Miss) {throw 'Missed ball'}
$world=[PracticeWorld]::new($map,256,245,0,350,375,$true)
$world.Advance(0,0.06)
if ($world.Deflections -ne 1) {throw 'Moving object'}
'Physics checks passed'
$trials=Import-Csv "$PSScriptRoot\..\results\stairs\trials.csv"
$groups=@($trials|Where-Object phase -eq train|Group-Object id)
if ($groups.Count -ne 96) {throw 'Expected 96 staircase positions'}
foreach ($case in $groups) {
    $choices=($case.Group.offset -join ',')
    if ($choices -ne '-15,-5,0,5,15' -or ($case.Group.target|Select-Object -Unique).Count -ne 1) {
        throw "Unmatched shot trials at position $($case.Name)"
    }
}
'Matched staircase trials passed'
$fixed=$map.ToCharArray()
$fixed[142]='2'
$world=[PracticeWorld]::new((-join $fixed),400,282,85,-340,376,$false)
1..25 | ForEach-Object {$world.Advance(0,0.01)}
if ($world.Removed -ne 0 -or $world.VY -lt 0 -or $world.Remaining -ne 65 -or $world.Map[142] -ne '2') {throw 'Permanent brick'}
'Permanent brick check passed'
