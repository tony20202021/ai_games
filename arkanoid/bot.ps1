param([switch]$WatchMode,[ValidateRange(0,3600)][int]$Seconds=30,[switch]$NewGame,[switch]$Observe,[switch]$Neural,[switch]$Learn,[switch]$RL,[switch]$Items,[string]$ModelPath="$PSScriptRoot\rl.bin",
    [switch]$Strategy,[switch]$TrainStrategy,[int]$Seed=0,
    [string]$ShotWeights="$PSScriptRoot\strategy\shots.bin")
$ErrorActionPreference='Stop'
if ($TrainStrategy) {$Strategy=$true}
if ($Strategy) {
    if ($Learn -or $Observe) {throw 'Use strategy separately from low-level training and observation'}
    Add-Type -Path "$PSScriptRoot\strategy\ShotPolicy.cs"
    if (!$Seed) {$Seed=Get-Random -Minimum 1 -Maximum 2147483647}
    $shot=[ShotPolicy]::new($ShotWeights,[bool]$TrainStrategy,$Seed)
    "Shot policy seed $Seed"
}
if ($Learn -and (!$NewGame -or $Observe)) {throw 'Use -Learn with -NewGame and without -Observe'}
$rlPath=[IO.Path]::GetFullPath($ModelPath)
if ($Learn -or $RL) {$Neural=$true}
if ($Neural) {
    Add-Type -Path "$PSScriptRoot\Policy.cs"
    $net=New-Object Policy
    if ($RL -or ($Learn -and (Test-Path $rlPath))) {$net.Load($rlPath)}
    else {$net.Load("$PSScriptRoot\policy.bin")}
}
Add-Type -Path "$PSScriptRoot\Tracker.cs","$PSScriptRoot\boss\BossDodge.cs" -ReferencedAssemblies System.Drawing
if ($Items -and !$Observe) {$dodge=[BossDodge]::new("$PSScriptRoot\results\boss-timing\policy.csv")}
if ($NewGame) {
    & "$PSScriptRoot\game.ps1" restart
    Start-Sleep -Seconds 3
}
. "$PSScriptRoot\control.ps1"
$hw=$proc.MainWindowHandle
function Set-Arrow([int]$direction,[bool]$down) {
    if (!$direction) {return}
    $vk,$scan=if ($direction -lt 0) {37,331} else {39,333}
    $lp=1+($scan -shl 16)
    $msg=256
    if (!$down) {$msg=257; $lp=$lp -bor 0xc0000000}
    if (![ArcWindow]::PostMessage($hw,$msg,$vk,$lp)) {throw 'Arrow message failed'}
}
$tracker=New-Object Tracker
$tracker.Resume=$WatchMode -and !$NewGame
$held=0
$fireDown=$false
$fireDue=0
$previousRemoved=0
$previousLives=4
$losses=0
$total=0
$log=[IO.StreamWriter]::new("$PSScriptRoot\tracking.csv")
try {
    $log.WriteLine('ms,x,y,vx,vy,paddle,target,arrow,hits,bricks,reserves,reward,item,itemX,itemY,balls,exit,fire,assist,width,laser,attached,aim,round,removed')
    if ($NewGame) {
        for ($attempt=0;$attempt -lt 15 -and !$tracker.Active;$attempt++) {
            Send-GameKey space
            Start-Sleep -Milliseconds 700
            $startup=Get-GameFrame
            try {$tracker.Update($startup,0)} finally {$startup.Dispose()}
        }
        if (!$tracker.Active) {Save-GameFrame; throw 'Could not start round 1'}
    }
    $timer=[Diagnostics.Stopwatch]::StartNew()
    $nextStart=0
    while ($Seconds -eq 0 -or $timer.Elapsed.TotalSeconds -lt $Seconds) {
        if ($proc.HasExited) {return}
        $bitmap=Get-GameFrame
        $ms=$timer.ElapsedMilliseconds
        try {$tracker.Update($bitmap,$ms)} finally {$bitmap.Dispose()}
        if ($WatchMode -and $tracker.Title -and $ms -ge $nextStart) {
            Set-Arrow $held $false
            $held=0
            if ($fireDown) {[void][ArcWindow]::PostMessage($hw,257,32,0xc0390001);$fireDown=$false}
            $tracker=New-Object Tracker
            $previousRemoved=0
            $previousLives=4
            if ($Strategy) {$shot=[ShotPolicy]::new($ShotWeights,$false,$Seed)}
            Send-GameKey space
            $nextStart=$ms+1500
            continue
        }
        $reward=0
        if ($tracker.Active) {
            $lost=[Math]::Max(0,($previousLives-$tracker.Reserves))
            $losses+=$lost
            $reward=($tracker.Removed-$previousRemoved)-5*$lost
            if ($tracker.NextRound) {
                $reward+=10
                "Round $($tracker.Round) at $ms ms, $($tracker.Bricks) bricks"
            }
            $previousLives=$tracker.Reserves
            $previousRemoved=$tracker.Removed
            $total+=$reward
            if ($Learn) {$net.Reward($reward)}
        }
        $next=if ($Observe) {0} elseif ($Learn) {$net.Sample($tracker.X,$tracker.Y,$tracker.VX,$tracker.VY,$tracker.Paddle,$ms)} elseif ($Neural) {$net.Choose($tracker.X,$tracker.Y,$tracker.VX,$tracker.VY,$tracker.Paddle)} else {$tracker.Direction}
        if ($Strategy -and $tracker.Active) {
            $shot.Observe($ms,$tracker.Round,$reward,$tracker.Y,$tracker.NextRound)
            $allow=$tracker.Balls -eq 1 -and !$tracker.ExitOpen -and !$tracker.Attached -and !$tracker.Item
            $next=$shot.Steer($ms,$next,$tracker.X,$tracker.Y,$tracker.VX,$tracker.VY,$tracker.Paddle,$tracker.Width,$tracker.Target,$tracker.Layout,$allow)
        }
        $original=$next
        if ($Items -and !$Observe -and $tracker.Active) {
            $next=$tracker.Assist($original)
            if ($tracker.Boss) {$next=$dodge.Choose($tracker,$next,$ms)}
            if ($Learn -and $next -ne $original -and $tracker.X -ge 0 -and $tracker.Paddle -ge 0) {$net.Override()}
            if (($fireDown -and $ms -ge $fireDue) -or (!$fireDown -and $tracker.Fire -and $ms -ge $fireDue)) {
                $fireDown=!$fireDown
                $msg=if ($fireDown) {256} else {257}
                $lp=if ($fireDown) {0x390001} else {0xc0390001}
                [void][ArcWindow]::PostMessage($hw,$msg,32,$lp)
                $fireDue=$ms+$(if ($fireDown) {45} else {100})
            }
        }
        if ($next -ne $held) {
            Set-Arrow $held $false
            $held=$next
            Set-Arrow $held $true
        }
        $log.WriteLine((@($ms,$tracker.X,$tracker.Y,[int]$tracker.VX,[int]$tracker.VY,$tracker.Paddle,$tracker.Target,$held,$tracker.Hits,$tracker.Bricks,$tracker.Reserves,$reward,$tracker.Item,$tracker.ItemX,$tracker.ItemY,$tracker.Balls,[int]$tracker.ExitOpen,[int]$fireDown,[int]($next -ne $original),$tracker.Width,[int]$tracker.Laser,[int]$tracker.Attached,$tracker.Aim,$tracker.Round,$tracker.Removed) -join ','))
        if (!$WatchMode -and $tracker.Active -and $tracker.Reserves -eq 0) {break}
        Start-Sleep -Milliseconds 8
    }
} finally {
    if ($fireDown) {[void][ArcWindow]::PostMessage($hw,257,32,0xc0390001)}
    try {Set-Arrow $held $false} finally {$log.Dispose()}
}
if ($Learn) {
    if (!$tracker.Active) {throw 'Board not detected'}
    "Decisions trained: $($net.Learn($rlPath))"
}
if ($Strategy) {
    $shot.Finish($ShotWeights,"$PSScriptRoot\strategy\shots.csv")
    "Shot decisions: $($shot.Decisions), time above bricks: $($shot.AboveMs) ms"
}
"Round: $($tracker.Round), bricks removed: $previousRemoved, lives lost: $losses, reward: $total"
"Estimated returns: $($tracker.Hits)"
Save-GameFrame
