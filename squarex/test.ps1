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
$current=[Planner]::Load("$PSScriptRoot\results\hunt\candidate.csv")
$layouts=Get-Content "$PSScriptRoot\results\hunt\candidate.csv"
foreach($sample in (@(1..7|ForEach-Object {"levels\map$_"})+@('results\hunt\blue','results\level1','results\level2-16'))){
    $bmp=[Drawing.Bitmap]::FromFile("$PSScriptRoot\$sample.png")
    $pixels=[int[]]::new(640*400)
    try{
        $data=$bmp.LockBits([Drawing.Rectangle]::new(0,0,640,400),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try{[Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)}
        finally{$bmp.UnlockBits($data)}
    }finally{$bmp.Dispose()}
    $agent.Read($pixels)
    if($sample -like '*blue'){
        if(!$agent.Map.Blue -or $agent.Map.Enemies.Count){throw 'Vulnerable enemy detection failed'}
        continue
    }
    if($sample -match 'map(\d)$'){
        $index=[int]$Matches[1]
        if($agent.Map.Layout -ne [int]$layouts[$index].Split(',')[0]){throw "Unknown layout $sample"}
        if($current.ForLayout($agent.Map.Layout).ToString() -ne ($layouts[$index] -split ',',2)[1]){throw 'Wrong policy'}
        $turn=$current.Choose($agent.Map,0,-1)
        if(!($agent.Map.Allowed -band [Board]::Road[0,$turn])){throw "Illegal start $sample"}
        continue
    }
    $expected=if($sample -like '*level1'){9}else{2}
    if([Board]::Count($agent.Map.Open) -ne $expected -or $agent.X -lt 0 -or !$agent.Map.Enemies.Count){throw "Frame mismatch $sample"}
}
if($agent.Map.Allowed -band [Board]::Road[14,1]){throw 'Blocked route'}
if(!$agent.Map.Trail){throw 'Trail missing'}
$board.Allowed=[Board]::Road[0,2]
if($policy.Choose($board,0,-1) -ne 2){throw 'Invalid move'}
'Square capture, real frames and legal directions passed'
$lives=[LifeCounter]::new()
$events=0
foreach($count in 4,4,2,3,3,3,3,3,3,0,0,0,0,0,0,3,3,3,3,3){
    if($lives.Update($count)){$events++}
}
if($events -ne 1 -or $lives.Count -ne 3){throw 'Duplicate life lost during redraw'}
'Life counter passed'
