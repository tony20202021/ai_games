$ErrorActionPreference='Stop'
$shared=Join-Path $PSScriptRoot '..\shared'
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Cat.cs","$PSScriptRoot\Practice.cs","$PSScriptRoot\RoomStudy.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$agent=[Cat]::new()
$frames=@{street='street';climb='street';fishbowl='fishbowl';aquarium='aquarium';cheese='cheese';'first\sample-12100'='hearts';'first\other-13204'='bonus';'first\other-11960'='tally'}
foreach($name in $frames.Keys){
    $bmp=[Drawing.Bitmap]::FromFile("$PSScriptRoot\results\$name.png")
    try{
        $data=$bmp.LockBits([Drawing.Rectangle]::new(0,0,640,400),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try{
            $pixels=[int[]]::new(640*400)
            [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)
        }finally{$bmp.UnlockBits($data)}
    }finally{$bmp.Dispose()}
    $scene=$agent.Observe($pixels)
    if($scene -ne $frames[$name]){throw "$name detected as $scene"}
}
if($agent.Observe([int[]]::new(640*400)) -ne 'other'){throw 'Blank frame detected as game'}
if(($agent.WindowMove(4,64) -join '+') -ne '274'){throw 'Missing down key'}
if($agent.WindowMove(4,64).Length -ne 0){throw 'Down held too long'}
if(([Cat]::new().WindowMove(-32,50) -join '+') -ne '276+274'){throw 'Missing diagonal'}
if(([Cat]::new().WindowMove(40,2) -join '+') -ne '275'){throw 'Unexpected jump'}
$log=Import-Csv "$PSScriptRoot\results\search.csv"
foreach($g in $log|Group-Object trial){
    if($g.Count -ne 5 -or @($g.Group.side|Sort-Object -Unique).Count -ne 1){throw 'Incomplete trial'}
}
$rank=$log|Group-Object walk,jump|Sort-Object {($_.Group|Measure-Object score -Sum).Sum} -Descending
$chosen=(Get-Content "$PSScriptRoot\results\opening.txt" -First 1)
if($chosen -ne $rank[0].Name.Replace(' ','')){throw 'Opening and search scores differ'}
"Alley Cat frame checks and opening $chosen passed"
