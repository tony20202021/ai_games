param([Parameter(Mandatory)][string]$Events,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot/../shared"
Add-Type -Path "$shared/Core.cs","$shared/FrameWindow.cs","$PSScriptRoot/Digger.cs","$PSScriptRoot/Scenes.cs","$PSScriptRoot/Strategy.cs","$PSScriptRoot/Review.cs","$shared/ActionValues.cs","$PSScriptRoot/PositionReview.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
$data=foreach($g in Import-Csv $Events|Group-Object series,run){
    $name=$g.Group[0].series
    $game=$g.Group[0].run
    if($name -notmatch '^[A-Za-z0-9_-]+$' -or $game -notmatch '^\d+-(candidate|rules)$'){throw "Invalid recording"}
    $rows=@($g.Group|Sort-Object {[int]$_.frame})
    $positions=[Digger]::LocalPositions("$PSScriptRoot/runs/$name/$game/play.frames.gz",[int[]]$rows.frame,[int[]]$rows.x,[int[]]$rows.y)
    for($i=0;$i -lt $rows.Count;$i++){
        $e=$rows[$i]
        $x=$positions[$i*2];$y=$positions[$i*2+1]
        $status=if([int]$e.frame-[int]$e.before -gt 3){'gap'}
            elseif($x -lt 0){'missing'}
            elseif([Math]::Abs($x-[int]$e.endX)+[Math]::Abs($y-[int]$e.endY) -le 24){'near'}
            else{'uncertain'}
        [pscustomobject]@{series=$name;run=$game;frame=$e.frame;status=$status;localX=$x;localY=$y;changed=$e.commandChanged}
    }
}
$data|Export-Csv $OutputFile -NoTypeInformation -Encoding ASCII
$data|Group-Object status|Select-Object Count,Name
