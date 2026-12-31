param(
    [Parameter(Mandatory)][string]$Folder,
    [ValidateRange(1,1000000)][int]$Through=1000000,
    [string]$Export
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Folder).Path
$matches=@(Import-Csv "$root\matches.csv"|Where-Object {[int]$_.cycle -le $Through})
$pairs=foreach($group in $matches|Group-Object cycle,level){
    if($group.Count -lt 2){continue}
    $a=@($group.Group|Where-Object policy -eq 'candidate')
    $b=@($group.Group|Where-Object policy -eq 'previous')
    if($a.Count -ne 1 -or $b.Count -ne 1 -or $a[0].pink -ne $b[0].pink){
        throw "Invalid pair $($group.Name)"
    }
    $a=$a[0];$b=$b[0]
    if($a.result -notin 'win','loss' -or $b.result -notin 'win','loss'){continue}
    [pscustomobject]@{
        cycle=[int]$a.cycle;level=[int]$a.level;pink=$a.pink
        candidate=$a.result -eq 'win';previous=$b.result -eq 'win'
        changed=$a.result -ne $b.result -or $a.frames -ne $b.frames -or $a.green -ne $b.green
        training=$a.training -eq 'True'
    }
}
if(!$pairs){throw 'No finished pairs'}
$summary=foreach($g in $pairs|Group-Object level){
    $items=$g.Group
    [pscustomobject]@{
        level=$g.Name;pairs=$g.Count;starts=@($items.pink|Sort-Object -Unique).Count
        candidate=@($items|Where-Object candidate).Count;previous=@($items|Where-Object previous).Count
        onlyCandidate=@($items|Where-Object {$_.candidate -and !$_.previous}).Count
        onlyPrevious=@($items|Where-Object {$_.previous -and !$_.candidate}).Count
        changed=@($items|Where-Object changed).Count
        training=@($items|Where-Object training).Count
    }
}
$summary
if($Export){
    $last=($pairs|Measure-Object cycle -Maximum).Maximum
    $levels=@($pairs.level|Sort-Object -Unique)
    if(@($pairs|Where-Object cycle -eq $last).Count -ne $levels.Count -or
       @($matches|Where-Object cycle -eq $last).Count -ne 2*$levels.Count){
        throw 'Latest cycle incomplete. Select an earlier -Through value.'
    }
    $dest=New-Item -ItemType Directory -Path $Export
    $summary|Export-Csv "$dest\summary.csv" -NoTypeInformation -Encoding ASCII
    $matches|Where-Object {[int]$_.cycle -le $last}|Export-Csv "$dest\matches.csv" -NoTypeInformation -Encoding ASCII
    Copy-Item "$root\network-$last\*" -Destination $dest.FullName
    Write-Output "Exported network $last"
}
