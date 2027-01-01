param([Parameter(Mandatory)][string[]]$Logs,[string]$OutFile)
$ErrorActionPreference='Stop'
$attempts=foreach($file in $Logs){
    $run=(Get-Item $file).Directory.Name
    $road=$null
    $last=$null
    $stage=1
    $game=1
    foreach($r in Import-Csv $file){
        $l=[int]$r.lane
        if($l -eq -2){throw 'Use checkpoints.ps1 for practice with retries'}
        if($road -and ($l -eq 0 -or $l -eq -1 -or $l -eq 12)){
            $won=$l -eq 12 -or ($l -eq 0 -and (([int]$r.homes -band (-bnot [int]$road.homes)) -ne 0))
            $result=if($l -eq 12){'board'}elseif($won){'home'}elseif(!$bank){'road'}elseif(!$river){'timeout'}elseif($last.lane -eq '11'){'finish'}else{'water'}
            [pscustomobject]@{run=$run;game=$game;stage=$stage;frame=$road.frame;end=$r.frame;elapsed=([int]$r.frame-[int]$road.frame);homes=$road.homes;target=$bank.target;launch=$river.frame;wait=if($river){[int]$river.frame-[int]$bank.frame}else{-1};last=$last.lane;x=$last.x;key=$last.key;result=$result}
            $road=$null
            if($l -eq 12){$stage++}
        }
        if($l -eq -1){$stage=1;$game++}
        if($l -eq 0 -and $r.key -eq '97'){$road=$r;$bank=$river=$null}
        if($l -eq 6 -and !$bank){$bank=$r}
        if($l -eq 6 -and $r.key -eq '97'){$river=$r}
        $last=$r
    }
}
if($OutFile){$attempts|Export-Csv $OutFile -NoTypeInformation -Encoding ASCII}
$attempts
