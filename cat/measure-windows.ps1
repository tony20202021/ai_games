param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\window-pairs.ps1"
$rows=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use local run names'}
    $files=Get-ChildItem "$PSScriptRoot\runs\$name\window-*\windows.csv" -File
    if(!$files){throw "No comparisons in $name"}
    foreach($file in $files){
        Measure-CatWindowPair $file $name
    }
}
$rows|Export-Csv -NoTypeInformation -Encoding ASCII -Path $OutputFile
foreach($field in 'pairs','old','new','changed'){"$field "+($rows|Measure-Object $field -Sum).Sum}
"improved "+@($rows|Where-Object {$_.new -gt $_.old}).Count
"regressed "+@($rows|Where-Object {$_.new -lt $_.old}).Count
