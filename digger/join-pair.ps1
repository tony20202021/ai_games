param([Parameter(Mandatory)][string]$Root,[Parameter(Mandatory)][int]$Index,[Parameter(Mandatory)][int]$Frames)
$ErrorActionPreference="Stop"
$pair="$Root/pair-$Index"
$i=$Index
$games=@(Import-Csv "$pair/comparison.csv")
if(($games.variant|Sort-Object) -join "," -ne "candidate,rules" -or $games.Count -ne 2 -or (($games[0].variant -eq 'candidate') -ne [bool]($i%2))){throw "Incorrect order in pair $i"}
foreach($game in $games){
    $variant=$game.variant
    if($variant -notin 'rules','candidate'){throw "Invalid variant $variant"}
    $dst=(New-Item "$root/$i-$variant" -ItemType Directory).FullName
    foreach($file in 'play-start.png','play-end.png','play.csv','play.frames.gz'){
        Copy-Item -LiteralPath "$pair/0-$variant/$file" -Destination $dst
    }
    "$i,$($game.delay),$($game.order),$variant,$Frames,$($game.points),$($game.shots)"|Add-Content "$root/comparison.csv" -Encoding ASCII
}
