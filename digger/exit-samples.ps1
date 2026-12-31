param([Parameter(Mandatory)][string]$Training,[Parameter(Mandatory)][string]$Validation,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$shared="$PSScriptRoot\..\shared"
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Digger.cs","$PSScriptRoot\Scenes.cs","$PSScriptRoot\Strategy.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
[Digger]::PreciseBags=$false
$seen=@{}
$records=foreach($split in 'training','validation'){
    $names=if($split -eq 'training'){$Training}else{$Validation}
    foreach($name in $names.Split(',')){
        if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Invalid run'}
        $root="$PSScriptRoot\runs\$name"
        if(!(Test-Path "$root\play-end.png")){throw "Not finished: $name"}
        foreach($dir in Get-ChildItem "$root\drop-*" -Directory){
            $file="$($dir.FullName)\fork.png"
            $id=(Get-FileHash $file).Hash
            if($seen.ContainsKey($id)){continue}
            $seen[$id]=$true
            $c=Import-Csv "$dir\case.csv"
            $actions=Import-Csv "$dir\branches.csv"
            foreach($d in 0,2){
                $a="RULD".Substring($d,1)
                $rows=@($actions|Where-Object {$_.action -eq $a -and $_.fire -eq '0'})
                if($rows.Count -ne 2 -or $rows[0].repeat -eq $rows[1].repeat){throw 'Missing repeat'}
                $f=[Digger]::ExitSample($file,$c.x,$c.y,$c.motion,$d)
                if(!$f){continue}
                [pscustomobject]@{split=$split;episode="$name-$($c.frame)";direction=$d;chosen=$rows[0].logged_direction;forward=$f[0];gem=$f[1];tunnel=$f[2];nextBag=$f[3];ahead=$f[4];danger=$f[5];deaths=($rows|Measure-Object grave -Sum).Sum;gain=($rows|Measure-Object gain -Sum).Sum}
            }
        }
    }
}
$records|Export-Csv -NoTypeInformation -Encoding ASCII $OutputFile
$records|Group-Object split|Select-Object Name,Count
