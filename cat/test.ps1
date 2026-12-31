$ErrorActionPreference='Stop'
$shared=Join-Path $PSScriptRoot '..\shared'
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Cat.cs","$PSScriptRoot\Practice.cs","$PSScriptRoot\RoomStudy.cs","$PSScriptRoot\Tank.cs","$PSScriptRoot\Motion.cs","$PSScriptRoot\Bird.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$agent=[Cat]::new()
$frames=@{'flight-15'='bird';'flight-45'='bird';released='bird';bird='bird';'tank\magenta'='aquarium';'tank\blue'='aquarium';street='street';climb='street';fishbowl='fishbowl';aquarium='aquarium';cheese='cheese';'first\sample-12100'='hearts';'first\other-13204'='bonus';'first\other-11960'='tally'}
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
    if($name -like 'tank\*'){
        $null=$agent.Dive(0,[int[]](10,180,60,2))
        $target=if($name -like '*blue'){@(232,282)}else{@(128,270)}
        if([math]::Abs($agent.CatX-$target[0]) -gt 24 -or [math]::Abs($agent.CatY-$target[1]) -gt 16){throw "$name cat missing at $($agent.CatX),$($agent.CatY)"}
    }
    if($scene -eq 'bird'){
        $ok=$agent.LocateBird()
        if($name -like 'flight-*'){
            $point=if($name -eq 'flight-15'){542,249,135,159}else{233,290,407,314}
            if(!$ok -or [math]::Abs($agent.BirdX-$point[0]) -gt 6 -or [math]::Abs($agent.BirdY-$point[1]) -gt 6 -or [math]::Abs($agent.CatX-$point[2]) -gt 10 -or [math]::Abs($agent.CatY-$point[3]) -gt 10){throw "Lost bird or cat in $name"}
        }
        if($name -eq 'bird' -and $agent.BirdX -ge 0){throw 'Detected a bird still in the cage'}
    }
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
$learned=[Motion]::new()
$learned.Fit("$PSScriptRoot\results\tank\train.csv")
$frozen=[Motion]::new()
$frozen.Load("$PSScriptRoot\results\tank\planner\motion.txt")
foreach($axis in 0,1){
    foreach($velocity in -20,-8,0,8,20){
        foreach($previous in -1,0,1){
            foreach($cmd in -1,0,1){
                $a=$learned.Predict($axis,$velocity,$previous,$cmd)
                $b=$frozen.Predict($axis,$velocity,$previous,$cmd)
                if([Math]::Abs($a-$b) -gt 0.00001){throw 'Motion coefficients differ from training data'}
            }
        }
    }
}
$learned.Evaluate("$PSScriptRoot\results\tank\test.csv",5)
'Motion fit and saved coefficients passed'
