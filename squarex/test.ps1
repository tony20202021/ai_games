$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\RiskNet.cs","$PSScriptRoot\TurnHistory.cs","$PSScriptRoot\Planner.cs","$PSScriptRoot\SquareAgent.cs" -ReferencedAssemblies System.Drawing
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
$current.AddBonus("$PSScriptRoot\results\extra\bonus.csv")
$layouts=Get-Content "$PSScriptRoot\results\hunt\candidate.csv"
function Read-SquareFrame($path){
    $bmp=[Drawing.Bitmap]::FromFile($path)
    $pixels=[int[]]::new(640*400)
    try{
        $data=$bmp.LockBits([Drawing.Rectangle]::new(0,0,640,400),[Drawing.Imaging.ImageLockMode]::ReadOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try{[Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)}
        finally{$bmp.UnlockBits($data)}
    }finally{$bmp.Dispose()}
    return ,$pixels
}
foreach($sample in (@(1..7|ForEach-Object {"levels\map$_"})+@('levels\bonus','results\extra\33500','results\extra\38000','results\extra\35500','results\extra\38500','levels\initials','levels\restart','levels\continue','levels\repeat','results\hunt\blue','results\level1','results\level2-16'))){
    $pixels=Read-SquareFrame "$PSScriptRoot\$sample.png"
    if([SquareAgent]::RepeatPractice($pixels) -ne ($sample -like '*repeat')){throw "Repeat practice mismatch $sample"}
    if($sample -like '*repeat'){continue}
    if([SquareAgent]::NewGamePrompt($pixels) -ne ($sample -like '*restart')){throw "New game prompt mismatch $sample"}
    if([SquareAgent]::ContinuePrompt($pixels) -ne ($sample -like '*continue')){throw "Continue mismatch $sample"}
    if($sample -like '*continue'){continue}
    $agent.Read($pixels)
    $won=$sample -like '*35500' -or $sample -like '*38500'
    if([SquareAgent]::ExtraEarned($pixels) -ne $won){throw "SQUARES reading failed on $sample"}
    if($won){continue}
    if($sample -like '*initials'){
        if(![SquareAgent]::Initials($pixels)){throw 'Missing score prompt'}
        continue
    }
    if($sample -like '*restart'){
        if(![SquareAgent]::ScoreBoard($pixels) -or [SquareAgent]::Initials($pixels)){throw 'Restart mistaken for initials'}
        continue
    }
    if([SquareAgent]::ScoreBoard($pixels)){throw 'False score board'}
    if($sample -like '*38000'){
        if(!$agent.Bonus -or $agent.Green -ne 20 -or $agent.Map.Open -ne (1 -shl 20)){throw 'Corner extra target missing'}
        if($current.ForLayout($agent.Map.Layout) -eq $current){throw 'Wrong extra policy'}
        continue
    }
    if($sample -like '*33500'){
        if(!$agent.Bonus -or $agent.Green -ne 19 -or $agent.Map.Open -ne (1 -shl 18)){throw 'Special target was not recognized'}
        continue
    }
    if($sample -like '*bonus'){
        if(!$agent.Bonus -or [Board]::Count($agent.Map.Open) -ne 20 -or $current.ForLayout($agent.Map.Layout) -eq $current){throw 'Bonus recognition failed'}
        if($agent.Next($pixels,$current) -lt 0){throw 'No bonus command'}
        continue
    }
    if($agent.Bonus){throw 'Unexpected bonus'}
    if($sample -like '*blue'){
        if(!$agent.Map.Blue -or $agent.Map.Enemies.Count){throw 'Vulnerable enemy detection failed'}
        continue
    }
    if($sample -match 'map(\d)$'){
        $index=[int]$Matches[1]
        if(!$agent.Map.Prize){throw "Missing prize in $sample"}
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
foreach($n in 2,1){1..6 | ForEach-Object {[void]$lives.Update($n)}}
1..12|ForEach-Object {if($lives.Update(0)){throw 'Blank frame counted as death'}}
if($lives.Count -ne 1){throw 'Last icon tracking failed'}
1..20|ForEach-Object {[void]$lives.Update(0)}
if($lives.Count -ne 0){throw 'Zero not confirmed'}
'Last reserve passed'
$production=[Planner]::Load("$PSScriptRoot\results\watch.csv")
$production.AddOpenings("$PSScriptRoot\results\openings\openings.csv")
$network=[RiskNet]::Load("$PSScriptRoot\results\network\risk.txt")
$production.Attach($network,40)
$board=[Board]::new()
$board.Allowed=[Board]::Road[0,2]
$board.Open=1
$board.Layout=33349309
if($production.Choose($board,0,-1) -ne 2){throw 'Illegal network move'}
$board.Pink=[uint64]131200
if($board.NearestPink() -ne 7){throw 'Opening recognition failed'}
$board.FirstPink=7
if($production.Choose($board,0,-1) -ne 2){throw 'Illegal opening move'}
'Neural model, endgame and opening selection passed'
$last=[Board]::new()
$last.Open=1
$last.Trail=[Board]::Borders[0] -bxor [Board]::Road[0,1]
$last.Enemies.Add(8)
$finisher=[Planner]::new(35,60,4,50,2)
$finisher.FinishAtClear(50)
if($finisher.Choose($last,0,-1) -ne 1){throw 'Missed final edge'}
$last.Visit(0,1)
if($last.Open){throw 'Board should be cleared'}
'Terminal route passed'
$tracker=[SquareAgent]::new()
$tracker.Motion=$true
foreach($case in @(@(12,0),@(22,1),@(22,1),@(18,0),@(32,1),@(24,0))){
    $tracker.BeginSample()
    if($tracker.Project(0,$case[0],0) -ne $case[1]){throw 'Wrong horizontal forecast'}
}
$tracker.Reset()
$tracker.BeginSample()
if($tracker.Project(0,30,0) -ne 0){throw 'Stale forecast'}
[void]$tracker.Project(6,0,-12)
$tracker.BeginSample()
if($tracker.Project(6,0,-24) -ne 0){throw 'Wrong vertical forecast'}
if(!$tracker.Approaching(0,2) -or $tracker.Approaching(6,0)){throw 'Opposite traffic direction'}
$tracker.BeginSample()
$tracker.BeginSample()
if($tracker.Project(6,0,-30) -ne 6){throw 'Forecast after occlusion'}
'Enemy motion passed'
$prompt=New-Object 'int[]' (640*400)
$start=[SquareAgent]::new()
$prompt[640*[SquareAgent]::CY(4)+[SquareAgent]::CX(0)]=0xff55ff
if($start.StartKey($prompt) -ne 274){throw 'Missed lower power-up'}
$prompt[640*[SquareAgent]::CY(0)+[SquareAgent]::CX(2)]=0xff55ff
if($start.StartKey($prompt) -ne 275){throw 'Missed closer power-up'}
$prompt[640*[SquareAgent]::CY(0)+[SquareAgent]::CX(2)]=0
$prompt[640*([SquareAgent]::CY(0)+38)+[SquareAgent]::CX(0)]=0x0000aa
if($start.StartKey($prompt) -ne 275){throw 'Blocked launch'}
'Practice launch passed'
$memory=[TurnHistory]::Load("$PSScriptRoot\results\history\history.txt")
$single=[TurnHistory]::Load("$PSScriptRoot\results\history\current.txt")
$features=[RiskNet]::Features($board,0,2)
$initial=$memory.Predict(0.3,$features)
$control=$single.Predict(0.3,$features)
if($memory.Predict(0.3,$features) -ne $initial){throw 'Predictions changed state'}
$memory.Remember($features)
$single.Remember($features)
if($single.Predict(0.3,$features) -ne $control){throw 'Current model depends on history'}
if($memory.Predict(0.3,$features) -eq $initial){throw 'History ignored'}
$memory.Reset()
if($memory.Predict(0.3,$features) -ne $initial){throw 'History persisted across lives'}
'History isolation passed'
$old=[Planner]::new(35,30,5,10,1)
$backup=[Planner]::new(0,187,5,79,1,237,33)
if($old.SwitchAt(0,$backup).ToString() -ne $old.ToString()){throw 'Unexpected change to default route'}
$combo=$old.SwitchAt(4,$backup)
if($combo.ToString() -ne "$old|4|$backup"){throw 'Switch weights lost'}
$probe=[Board]::new()
$probe.Enemies.Add(2)
foreach($mask in 31,15,7,3,1){
    $probe.Open=$mask
    $expected=if($mask -eq 31){$old}else{$backup}
    if($combo.Choose($probe,0,-1) -ne $expected.Choose($probe,0,-1)){throw 'Unexpected route at threshold'}
}
'Route switch passed'
$profileRoot="$PSScriptRoot\results\strategy24"
$mix=[Planner]::Load("$profileRoot\policy.csv")
$mix.LoadNetwork($profileRoot)
$basePolicy=[Planner]::Load("$PSScriptRoot\results\watch.csv")
$altPolicy=[Planner]::Load("$PSScriptRoot\results\reserve\candidate.csv")
foreach($layout in 473536,33343103,33349309,29207007,33080895,4543812,18295249){
    $expected=if($layout -eq 18295249){$altPolicy}else{$basePolicy}
    if($mix.ForLayout($layout).ToString() -ne $expected.ForLayout($layout).ToString()){throw "Profile mismatch at $layout"}
}
$sourceAgent=[SquareAgent]::new()
$sourceAgent.X=134
$sourceAgent.Y=14
$sourceAgent.Turns=42
$sourceAgent.Map.FirstPink=12
$branch=$sourceAgent.AfterAction(2)
$branch.Map.Enemies.Add(1)
if($sourceAgent.Map.Enemies.Count -or $branch.Map.FirstPink -ne 12 -or $branch.Turns -ne 42 -or $branch.X -ne 134){throw 'Branch state mismatch'}
'Policy table and independent training branches passed'
$respawn=[SquareAgent]::new()
$respawn.Frame=15
$respawn.AwaitRestart(4543812)
$respawn.Frame=210
$respawn.X=182
$respawn.Y=240
if($respawn.ResumeAtStart()){throw 'Released during animation'}
$respawn.X=104
$respawn.Y=14
$respawn.Map.Layout=4539716
if($respawn.ResumeAtStart()){throw 'First redraw should not trigger action'}
$respawn.Frame=214
if(!$respawn.ResumeAtStart() -or $respawn.Map.Open -ne 4543812){throw 'Missing restored square'}
$respawn.AwaitRestart(4543812)
$respawn.X=-1
$respawn.Frame=650
if(!$respawn.ResumeAtStart()){throw 'Restart guard never released'}
$respawn.AwaitRestart(29207007)
$respawn.X=104
$respawn.Map.Layout=29196767
[void]$respawn.ResumeAtStart()
if(!$respawn.ResumeAtStart() -or $respawn.Map.Open -ne 29207007){throw 'Missing two restored squares'}
'Resume at start passed'
$dataset=[RiskNet+Dataset]::new()
1..5|ForEach-Object {$dataset.X.Add([double[]]::new(16))}
$dataset.Finish($false)
1..6|ForEach-Object {$dataset.X.Add([double[]]::new(16))}
$dataset.Finish($true)
1..2|ForEach-Object {$dataset.X.Add([double[]]::new(16))}
$dataset.Finish($false)
$long=$dataset.WithHorizon(24)
if($long.Y[4] -or !$long.Y[5] -or !$long.Y[10] -or $long.Y[11] -or $dataset.Y[5]){throw 'Horizon crossed episode boundary'}
$mix=[Planner]::Load("$PSScriptRoot\results\horizons\profile\policy.csv")
$mix.LoadNetwork("$PSScriptRoot\results\horizons\profile")
$far=[Planner]::Load("$PSScriptRoot\results\watch.csv")
$far.LoadNetwork("$PSScriptRoot\results\horizons\h24")
$short=[Planner]::Load("$PSScriptRoot\results\robust16\candidate.csv")
$short.LoadNetwork("$PSScriptRoot\results\cycle16")
foreach($layout in 29207007,33080895,4543812,18295249){
    $ref=if($layout -eq 29207007 -or $layout -eq 33080895){$far}else{$short}
    $sample=[Board]::new()
    $sample.Layout=$sample.Open=$layout
    $sample.Pink=256
    $sample.Enemies.Add(13)
    foreach($node in 1,4,8,11,14,18,23,26,32){
        if($mix.Choose($sample,$node,-1) -ne $ref.Choose($sample,$node,-1)){throw "Network override failed on $layout"}
    }
}
'Horizon boundaries and per-map network selection passed'
$bonusRoute=[Planner]::Load("$PSScriptRoot\results\watch.csv")
$normal=$bonusRoute.ForLayout(4543812)
$bonusRoute.AddBonus("$PSScriptRoot\results\bonusSearch\bonus.csv")
$loaded=$bonusRoute.ForLayout(15724526)
if("15724526,$loaded" -ne (Get-Content "$PSScriptRoot\results\bonusSearch\bonus.csv" -First 1)){throw 'Bonus parameters lost'}
if($normal -ne $bonusRoute.ForLayout(4543812)){throw 'Bonus changed a regular level'}
$rng=[Random]::new(46235)
1..50|ForEach-Object {
    $mutant=$loaded.MutateBonus($rng)
    if($mutant.ToString() -notmatch '\|[1-6]\|'){throw 'Missing bonus endgame'}
}
'Bonus policy isolation and switch thresholds passed'
$respawn=[RestartDetector]::new()
$player=[SquareAgent]::new()
$player.Map.Layout=33349309
$player.X=104
$player.Y=14
if($respawn.Update($player,33349309)){throw 'Opening counted as loss'}
$player.Map.Trail=16
$player.X=188
if($respawn.Update($player,33349309)){throw 'Moving counted as loss'}
$player.Map.Trail=0
$player.X=104
$player.Map.Layout=33349309 -band (-bnot 1)
if($respawn.Update($player,33349309)){throw 'Incomplete board counted as restart'}
$player.Map.Layout=33349309
if(!$respawn.Update($player,33349309)){throw 'Unlimited restart missed'}
if($respawn.Update($player,33349309)){throw 'Duplicate unlimited restart'}
$player.Map.Trail=16
$null=$respawn.Update($player,33349309)
$player.Map.Trail=0
$null=$respawn.Update($player,0)
if($respawn.Update($player,33349309)){throw 'New board counted as restart'}
'Unlimited restart and level boundary passed'
foreach($n in 1..7){
    $pixels=Read-SquareFrame "$PSScriptRoot\results\victory\level$n.png"
    $digit=[LifeCounter]::Digit($pixels,605,242,0xffff55)
    if($digit -ne $n){throw "Digit $n recognized as $digit"}
}
$pixels=Read-SquareFrame "$PSScriptRoot\results\unlimited\extra.png"
if([LifeCounter]::Read($pixels) -ne 5){throw 'Missed fifth cube'}
'Cube counter above four and HUD digits passed'
$lossFrame=Read-SquareFrame "$PSScriptRoot\results\unlimited\9500.png"
if(![RestartDetector]::Lost($lossFrame) -or [RestartDetector]::Lost($pixels)){throw 'Wrong loss banner'}
$player.Map.Trail=16
$null=$respawn.Update($player,33349309)
if(!$respawn.Update($player,33349309,$true)){throw 'Blocked loss banner'}
if($respawn.Update($player,33349309,$true)){throw 'Duplicate banner'}
$player.Map.Trail=0
if($respawn.Update($player,33349309)){throw 'Duplicate restart after banner'}
'Loss banner grouping passed'
$after=[Planner]::Load("$PSScriptRoot\results\afterPower\candidate.csv")
$before=[Planner]::Load("$PSScriptRoot\results\watch.csv")
$spent=[Planner]::Load("$PSScriptRoot\results\reserve\candidate.csv")
$diff=0
foreach($state in 'pink','blue','empty'){
    $b=[Board]::new()
    $b.Layout=$b.Open=4543812
    if($state -eq 'pink'){$b.Pink=256}
    if($state -eq 'blue'){$b.Blue=256}else{$b.Enemies.Add(13)}
    foreach($node in 1,4,8,11,14,18,23,26,32){
        $opening=$before.Choose($b,$node,-1)
        $late=$spent.Choose($b,$node,-1)
        if($late -ne $opening){$diff++}
        $want=if($state -eq 'empty'){$late}else{$opening}
        if($after.Choose($b,$node,-1) -ne $want){throw "Wrong power phase $state"}
    }
}
if(!$diff){throw 'No contrasting power phase'}
'Power phases passed'
