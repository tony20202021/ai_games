$ErrorActionPreference='Stop'
$shared=Join-Path $PSScriptRoot '..\shared'
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Cat.cs","$PSScriptRoot\Practice.cs","$PSScriptRoot\RoomStudy.cs","$PSScriptRoot\Tank.cs","$PSScriptRoot\Motion.cs","$PSScriptRoot\Bird.cs","$PSScriptRoot\Hearts.cs","$PSScriptRoot\Windows.cs","$PSScriptRoot\Dogs.cs","$PSScriptRoot\Series.cs","$PSScriptRoot\Shelf.cs","$PSScriptRoot\ShelfRoute.cs","$PSScriptRoot\Maneuvers.cs","$PSScriptRoot\Tracks.cs","$PSScriptRoot\Bins.cs","$PSScriptRoot\StreetStudy.cs","$PSScriptRoot\WindowNet.cs","$PSScriptRoot\Online.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
Add-Type -AssemblyName System.Drawing
$agent=[Cat]::new()
$frames=@{bonus='bonus';'tank\fade-a'='aquarium';'tank\fade-b'='aquarium';'top-layout'='shelf';'top-shelf'='shelf';'maneuvers\mouse'='street';'maneuvers\rope-cat'='street';'maneuvers\4-744'='bird';'maneuvers\4-780'='bird';'maneuvers\4-840'='bird';'maneuvers\7-342'='street';'maneuvers\edge-1000'='street';'maneuvers\walk-28-108'='street';'maneuvers\walk-20-108'='street';'maneuvers\window-3849'='street';'maneuvers\3-60'='bird';'maneuvers\3-168'='bird';'dogs\dogs-6666'='dogs';'dogs\dogs-8520'='dogs';climber='shelf';'idle-shelf'='shelf';'upper-heart'='hearts';'dogs\start'='dogs';'dogs\probe-1800'='dogs';'dogs\after-0'='dogs';'dogs\after-1'='dogs';dogs='dogs';dogs2='dogs';jump='street';fall='street';upper='street';ground='street';low='hearts';pair='hearts';shelf='shelf';'flight-15'='bird';'flight-45'='bird';released='bird';bird='bird';'tank\magenta'='aquarium';'tank\blue'='aquarium';street='street';climb='street';fishbowl='fishbowl';aquarium='aquarium';cheese='cheese';'first\sample-12100'='hearts';'first\other-13204'='bonus';'first\other-11960'='tally'}
$shelfShots=@{}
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
    if($name -eq 'maneuvers\mouse' -and $agent.CatY -in (60..80)){throw "Mouse $($agent.CatX) $($agent.CatY)"}
    if($name -eq 'maneuvers\rope-cat' -and [math]::Abs($agent.CatX-68) -gt 12){throw 'Missed cat beside mouse'}
    if($name -eq 'street' -and ($agent.BinPair($true) -join ',') -ne '80,160'){throw 'First bin pair'}
    if($name -eq 'maneuvers\window-3849' -and ($agent.BinPair($false) -join ',') -ne '224,144'){throw 'Second bin pair'}
    if($name -like 'maneuvers\*'){
        $agent.ReadHound()
        $hound=@{'maneuvers\4-744'=442;'maneuvers\4-780'=536;'maneuvers\4-840'=-1;'maneuvers\7-342'=130;'maneuvers\edge-1000'=-1}
        if($hound.ContainsKey($name) -and [math]::Abs($agent.HoundX-$hound[$name]) -gt 12){throw "Dog recognition $name $($agent.HoundX)"}
        if($agent.Fighting -ne ($name -eq 'maneuvers\edge-1000')){throw "Fight recognition $name"}
    }
    if($name -like 'maneuvers\3-*'){
        $agent.ReadFloor()
        $bx=if($name -like '*60'){16}else{156}
        if($agent.Prints -lt 12 -or [math]::Abs($agent.BroomX-$bx) -gt 12){throw "Floor error $name $($agent.Prints) $($agent.BroomX)"}
        if($bx -eq 16 -and [math]::Abs($agent.FloorCat-212) -gt 16){throw 'Lost cat on floor'}
    }
    if($name -in 'tank\blue','tank\magenta'){
        $null=$agent.Dive(0,[int[]](10,180,60,2))
        $target=if($name -like '*blue'){@(232,282)}else{@(128,270)}
        if([math]::Abs($agent.CatX-$target[0]) -gt 24 -or [math]::Abs($agent.CatY-$target[1]) -gt 16){throw "$name cat missing at $($agent.CatX),$($agent.CatY)"}
    }
    if($name -in 'idle-shelf','climber','top-shelf','top-layout'){$shelfShots[$name]=$pixels}
    if($scene -eq 'dogs'){
        $count=$agent.Bowls()
        if($name -eq 'dogs\dogs-8520'){
            if($count -ne 2){throw 'Expected two bowls in the second layout'}
        }elseif($name -eq 'dogs\probe-1800'){
            if($count -ne 3){throw 'Wrong late bowl count'}
        }elseif($name -eq 'dogs\after-1'){
            if($count -ge 12){throw 'Did not see empty bowl'}
        }elseif($count -ne 12){throw "Wrong bowl count in $name"}
        if($name -eq 'dogs' -and [math]::Abs($agent.CatX-32) -gt 12){throw 'Found lamp instead of cat'}
    }
    if($scene -eq 'bird'){
        $ok=$agent.LocateBird()
        if($name -like 'flight-*'){
            $point=if($name -eq 'flight-15'){542,249,135,159}else{233,290,407,314}
            if(!$ok -or [math]::Abs($agent.BirdX-$point[0]) -gt 6 -or [math]::Abs($agent.BirdY-$point[1]) -gt 6 -or [math]::Abs($agent.CatX-$point[2]) -gt 10 -or [math]::Abs($agent.CatY-$point[3]) -gt 10){throw "Lost bird or cat in $name"}
        }
        if($name -eq 'bird' -and $agent.BirdX -ge 0){throw 'Detected a bird still in the cage'}
    }
    if($name -eq 'low' -and $agent.LocatePair()){throw 'Mistook border for player'}
    if($name -eq 'pair'){
        if(!$agent.LocatePair() -or [math]::Abs($agent.CatX-170) -gt 15 -or [math]::Abs($agent.PartnerX-350) -gt 15){throw 'Pair tracking failed'}
    }
    if($name -eq 'street' -and ($agent.Bins() -join ',') -ne '80,304,160,288,240,304,336,304,512,304,592,288'){throw "First bin layout $($agent.Bins())"}
    if($name -eq 'maneuvers\window-3849'){
        if(($agent.Bins() -join ',') -ne '80,288,144,288,224,304,352,304,576,288'){throw "Later bin layout $($agent.Bins())"}
        if($agent.BinWalk($true,20) -ne 14){throw 'Missed first tall bin'}
    }elseif($name -like 'maneuvers\walk-*'){
        $occupied=$name -like '*28-*'
        if($agent.Occupied(160,288) -ne $occupied -or $agent.Occupied(336,304) -eq $occupied){throw "Occupancy error $name"}
    }elseif($scene -eq 'street' -and $name -notlike 'maneuvers\*'){
        $where=@{street=14,374;climb=204,180;jump=218,202;fall=260,158;upper=390,70;ground=460,336}
        if([math]::Abs($agent.CatX-$where[$name][0]) -gt 12 -or [math]::Abs($agent.CatY-$where[$name][1]) -gt 12){throw "Player location mismatch on $name"}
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
[Cat]::Policies="$PSScriptRoot\results\windows"
$agent.LoadWindows()
if($agent.Match(146,-24) -ne 6 -or $agent.Match(-146,-24) -ne 5){throw 'Upward transfer failed'}
if($agent.Match(100,34) -ne 8 -or $agent.Match(-100,34) -ne 7){throw 'Downward transfer failed'}
if($agent.Match(400,170) -ne -1){throw 'Window match outside the training region'}
'Window table and horizontal reflection passed'
$agent.BeginClimb()
$null=$agent.Observe($shelfShots['idle-shelf'])
if($agent.ClimbHeight() -ne 0){throw 'First frame should initialize the bookcase'}
$null=$agent.Observe($shelfShots['climber'])
$climb=$agent.ClimbHeight()
if([math]::Abs($agent.CatX-433) -gt 12 -or [math]::Abs($climb-76) -gt 12){throw 'Shelf tracking failed'}
$agent.BeginClimb()
$null=$agent.Observe($shelfShots['top-layout'])
$null=$agent.ClimbHeight()
$null=$agent.Observe($shelfShots['top-shelf'])
$climb=$agent.ClimbHeight()
if([math]::Abs($agent.CatX-542) -gt 12 -or [math]::Abs($climb-298) -gt 12){throw "Lost cat above flowers at $($agent.CatX) $climb"}
'Shelf background subtraction passed'
$net=[WindowNet]::new()
$net.Load("$PSScriptRoot\results\window-net\windows.net")
if($net.Evaluate("$PSScriptRoot\results\window-net\test.csv") -ne 'snapshots=46 possible=20 chosen=15 all=55/414'){throw 'Window inference regression'}
'Window network, floor and lid checks passed'
$dir="$PSScriptRoot\results\window-net-v2"
foreach($weights in 'windows','tuned'){
    $net.Load("$dir\$weights.net")
    $hits=if($weights -eq 'windows'){21}else{23}
    if($net.Evaluate("$dir\test.csv") -ne "snapshots=58 possible=27 chosen=$hits all=35/522"){throw "New window model regression $weights"}
}
'Expanded window models passed'
$routes="$PSScriptRoot\results\routes"
$temp=[IO.Path]::GetTempFileName()
try{
    if([Cat]::FitRoutes("$routes\moves.csv",$temp) -ne 793){throw 'Wrong movement count'}
    if([IO.File]::ReadAllText($temp).Trim().Replace("`r","") -ne [IO.File]::ReadAllText("$routes\routes.csv").Trim().Replace("`r","")){throw 'Movement fit regression'}
}finally{Remove-Item -LiteralPath $temp}
'Shelf movement examples reproduced'
$net.Load("$dir\tuned.net")
$before=0.0
$after=$net.Reinforce(140,204,-60,-140,5,$true,[ref]$before)
if($after -le $before){throw 'Successful command should gain weight'}
$after=$net.Reinforce(500,204,60,-140,6,$false,[ref]$before)
if($after -ge $before){throw 'Failed command should lose weight'}
'Online credit assignment passed'
$motion="$PSScriptRoot\results\window-motion"
$net.Load("$motion\motion.net")
if($net.Evaluate("$motion\test.csv") -ne 'snapshots=58 possible=27 chosen=22 all=35/522'){throw 'Motion network regression'}
$tracker=New-Object StreetMotion
$tracker.Observe('street',15,180,4)
$tracker.Observe('street',-1,-1,10)
$tracker.Observe('street',33,164,16)
if($tracker.dt -ne 12 -or $tracker.mx -ne 18 -or $tracker.my -ne -16){throw 'Street displacement regression'}
$tracker.Observe('other',-1,-1,22)
$tracker.Observe('street',42,159,28)
if($tracker.dt){throw 'History crossed a scene boundary'}
$tracker.Observe('street',60,110,70)
if($tracker.dt){throw 'Stale observation'}
$tracker.Observe('street',260,100,76)
if($tracker.dt){throw 'Discontinuous observation'}
$net.Load("$dir\tuned.net")
if($net.Evaluate("$dir\test.csv") -ne 'snapshots=58 possible=27 chosen=23 all=35/522'){throw 'Original network regression'}
'Window motion and previous model passed'
