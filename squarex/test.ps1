$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\Planner.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
Add-Type -AssemblyName System.Drawing
$board=[Board]::new()
$board.Open=1
$board.Visit(0,1)
$board.Visit(1,2)
$board.Visit(7,3)
if($board.Open -ne 1){throw 'Premature capture'}
$board.Visit(6,0)
if($board.Open -ne 0){throw 'Failed to close square'}
$agent=[SquareAgent]::new()
$policy=[Planner]::Load("$PSScriptRoot\results\candidate.csv")
foreach($sample in 'level1','level2-16'){
    $bmp=[Drawing.Bitmap]::FromFile("$PSScriptRoot\results\$sample.png")
    $pixels=[int[]]::new(640*400)
    try{
        $data=$bmp.LockBits([Drawing.Rectangle]::new(0,0,640,400),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try{[Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)}
        finally{$bmp.UnlockBits($data)}
    }finally{$bmp.Dispose()}
    $agent.Read($pixels)
    $expected=if($sample -eq 'level1'){9}else{2}
    if([Board]::Count($agent.Map.Open) -ne $expected -or $agent.X -lt 0 -or !$agent.Map.Enemies.Count){throw "Frame mismatch $sample"}
}
if($agent.Map.Allowed -band [Board]::Road[14,1]){throw 'Blocked route'}
if(!$agent.Map.Trail){throw 'Trail missing'}
$board.Allowed=[Board]::Road[0,2]
if($policy.Choose($board,0,-1) -ne 2){throw 'Invalid move'}
'Square capture, real frames and legal directions passed'
