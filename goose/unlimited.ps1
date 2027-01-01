# Build a separate DOSBox game directory, never write to the installed or normal game.
function Initialize-GooseTraining([string]$SourceRoot){
    $original=Join-Path $SourceRoot 'game/GOOSE.EXE'
    if((Get-FileHash -LiteralPath $original -Algorithm SHA256).Hash -ne '631FFED20BB29E564B455D9185220D30DC1C35964BD9F7AEB421CAD4567C4A0B'){
        throw 'Unknown Star Goose build. Training copy was not patched.'
    }
    $bytes=[IO.File]::ReadAllBytes($original)
    if([BitConverter]::ToString($bytes,0x1015,3) -ne 'E8-11-15' -or
       [BitConverter]::ToString($bytes,0x2529,4) -ne 'FF-0E-34-95'){throw 'Unexpected reserve routine'}
    # Skip CALL 2529h (reserve decrement and icon removal). Keep normal crash and respawn.
    $bytes[0x1015]=$bytes[0x1016]=$bytes[0x1017]=0x90
    $root=Join-Path $SourceRoot 'unlimited'
    $game=Join-Path $root 'game'
    New-Item -ItemType Directory -Force $game | Out-Null
    foreach($name in 'HISCORES','BIRD1.X','BIRD2.X','BLOX.X','INTRO.X','NEWBIRD.X','PODZ1.X'){
        $target=Join-Path $game $name
        if(!(Test-Path -LiteralPath $target)){Copy-Item -LiteralPath (Join-Path "$SourceRoot/game" $name) -Destination $target}
    }
    $exe=Join-Path $game 'GOOSE.EXE'
    if(!(Test-Path -LiteralPath $exe)){[IO.File]::WriteAllBytes($exe,$bytes)}
    if([Convert]::ToBase64String([IO.File]::ReadAllBytes($exe)) -cne [Convert]::ToBase64String($bytes)){throw 'Training executable differs from expected build'}
    return $root
}
