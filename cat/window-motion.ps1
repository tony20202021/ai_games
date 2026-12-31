param([Parameter(Mandatory)][string]$OutputFolder)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\WindowNet.cs","$PSScriptRoot\..\shared\ActionValues.cs"
$dest=New-Item $OutputFolder -ItemType Directory
foreach($name in 'train','test'){
    $cache=@{}
    $rows=foreach($s in Import-Csv "$PSScriptRoot\results\window-net-v2\$name.csv"){
        $ep=$s.episode
        if(!$cache.ContainsKey($ep)){
            $lookup=@{}
            $track=New-Object StreetMotion
            foreach($r in Import-Csv "$PSScriptRoot\runs\$ep\play.csv"){
                $track.Observe($r.scene,[int]$r.x,[int]$r.y,[long]$r.frame)
                if($r.scene -ne 'street' -or [int]$r.x -lt 0 -or [int]$r.y -lt 0){continue}
                $lookup["window-$($r.frame)"]=@($r.x,$r.y,$track.mx,$track.my,$track.dt)
            }
            $cache[$ep]=$lookup
        }
        $v=$cache[$ep][$s.frame]
        if(!$v -or $v[0] -ne $s.x -or $v[1] -ne $s.y){throw "Missing or mismatched $ep $($s.frame)"}
        ($s.PSObject.Properties.Value + $v[2..4]) -join ','
    }
    $header=Get-Content "$PSScriptRoot\results\window-net-v2\$name.csv" -First 1
    @("$header,mx,my,dt")+$rows|Set-Content "$dest\$name.csv" -Encoding ASCII
}
[WindowNet]::SelectEpochs("$dest\train.csv","$dest\motion.net","$dest\folds.csv")
$net=New-Object WindowNet
$net.Load("$dest\motion.net")
$net.Evaluate("$dest\test.csv")
