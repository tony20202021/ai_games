param([switch]$CollectLabels,[string]$Folder="$PSScriptRoot\results\window-net")
$ErrorActionPreference='Stop'
Add-Type -Path "$PSScriptRoot\..\shared\ActionValues.cs","$PSScriptRoot\WindowNet.cs"
function Export-WindowLabels([int[]]$Games,[string]$Prefix,[string]$File){
    $rows=foreach($n in $Games){
        $states=Get-ChildItem "$PSScriptRoot\runs\pool$n" -Filter 'window-*.gz' -File|Sort-Object Name
        if(!$states){throw "Missing pool$n"}
        foreach($state in $states){
            $frame=$state.BaseName
            $lines=@(Import-Csv "$PSScriptRoot\runs\$Prefix$n\$frame\windows.csv")
            if($lines.Count -ne 9){throw "Incomplete pool$n/$frame"}
            $first=$lines[0]
            for($i=0;$i -lt 9;$i++){
                $v=$lines[$i]
                if([int]$v.action -ne $i -or [int]$v.second -ne $i -or $v.x -ne $first.x -or $v.y -ne $first.y -or $v.windows -ne $first.windows){throw "Invalid pool$n/$frame"}
            }
            @("pool$n",$frame,$first.x,$first.y,$first.windows,$($lines.win -join ',')) -join ','
        }
    }
    @('episode,frame,x,y,mask,idle,up,down,left,right,ul,ur,dl,dr')+$rows|Set-Content $File -Encoding ASCII
}
if($CollectLabels){
    New-Item -ItemType Directory -Force $Folder|Out-Null
    Export-WindowLabels (27..36) 'training' "$Folder\train.csv"
    Export-WindowLabels (37..40) 'holdWindows' "$Folder\test.csv"
}
$ids=@(Import-Csv "$Folder\train.csv"|ForEach-Object {$_.episode})
if(Import-Csv "$Folder\test.csv"|Where-Object {$ids -contains $_.episode}){throw 'Training and evaluation episodes overlap'}
[WindowNet]::Train("$Folder\train.csv","$Folder\windows.net")
$net=[WindowNet]::new()
$net.Load("$Folder\windows.net")
foreach($set in 'train','test'){"$set "+$net.Evaluate("$Folder\$set.csv")}
