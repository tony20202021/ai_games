param([Parameter(Mandatory)][string[]]$Batches,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$entries=foreach($batch in $Batches){
    foreach($file in Get-ChildItem -LiteralPath $batch -Filter windows.csv -Recurse -File){
        $trial=Import-Csv $file.FullName|Where-Object {[int]$_.trial -lt 9 -and $_.win -eq '1'}|Sort-Object {[int]$_.frames}|Select-Object -First 1
        if(!$trial -or [int]$trial.x -lt 0){continue}
        $bits=[int]$trial.windows
        if(!$bits -or ($bits -band ($bits-1))){continue}
        $w=[int][Math]::Log($bits,2)
        $dx=80+160*($w%4)-[int]$trial.x
        $dy=64+64*[Math]::Floor($w/4)-[int]$trial.y
        $action=[int]$trial.action
        if($dx -lt 0 -and $action -ge 3){$action+=if($action%2){1}else{-1}}
        "$([Math]::Abs($dx)),$dy,$action"
    }
}
if(!$entries){throw 'No single-direction wins in batches'}
$entries|Sort-Object -Unique|Set-Content -LiteralPath $OutputFile -Encoding ASCII
