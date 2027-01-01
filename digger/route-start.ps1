# Match the controller's spawn check. One observation every three ticks,
# with at least ten missing observations before a respawn.
function Test-DiggerRouteStart([string[]]$Row,[int]$PreviousVisible){
    $t=[int]$Row[0]
    return ($Row[10] -in 'route_0','route_1','route_2','route_3') -and ($t -eq 0 -or $t-$PreviousVisible -ge 33) -and
        [Math]::Abs([int]$Row[1]-160) -le 8 -and [Math]::Abs([int]$Row[2]-187) -le 8
}
