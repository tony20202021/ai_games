$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
. ./setup.ps1
$dir='results/third'
$pick=Import-Csv "$dir/last-pickup.csv"
$blue=$pick|Where-Object mask -eq 31|Select-Object -First 1
$six=$pick|Where-Object mask -eq 63|Select-Object -First 1
$loss=$pick|Where-Object lives -eq 1|Select-Object -First 1
if($blue.frame -ne 9024 -or $six.frame -ne 9204 -or $six.lives -ne 2 -or $loss.frame -ne 9576){throw 'Last two pickups'}
$trace=Import-Csv "$dir/six.csv"
if($trace[0].level -ne 1 -or $trace[-1].level -ne 2){throw 'Unexpected level'}
$b=Import-Csv "$dir/branch-489.csv"
if($b.mask -ne 63 -or $b.change -ne 24 -or $b.second -ne 328){throw 'Incorrect maneuver'}
$sample=New-Object 'int[]' (640*400)
$other=New-Object 'int[]' (640*400)
for($y=48;$y -lt 300;$y+=8){
    for($x=80;$x -lt 560;$x+=14){
        $sample[$y*640+$x]=$y*640+$x
        $other[($y-6)*640+$x]=$y*640+$x
    }
}
if(![Goose]::SameEntrance($sample,$other)){throw 'Missed shifted entrance'}
[Array]::Clear($other,0,$other.Length)
if([Goose]::SameEntrance($sample,$other)){throw 'False entrance match'}
'Finish checks passed'
foreach($name in 'repeat','gates-six'){
    $data=Import-Csv "$dir/$name.csv"
    $pickup=$data|Where-Object {$_.level -eq 2 -and $_.event -eq 'pickup32'}|Select-Object -First 1
    $exit=$data|Where-Object {$_.level -eq 2 -and $_.mask -eq 63 -and $_.event -eq 'exit'}|Select-Object -First 1
    $loss=$data|Where-Object {$_.level -eq 2 -and $_.mask -eq 63 -and $_.event -eq 'loss'}|Select-Object -First 1
    if($pickup.life -ne 2 -or $pickup.mask -ne 63 -or [int]$exit.t -le [int]$pickup.t -or ([int]$loss.t-[int]$exit.t) -notin 51,54){throw "Missing tunnel transition $name"}
}
$branch=Import-Csv "$dir/exit.csv"
if($branch.mask -ne 63 -or [int]$branch.elapsed-[int]$branch.exitAt -ne 381){throw 'Exit study'}
'Exit timing checks passed'
