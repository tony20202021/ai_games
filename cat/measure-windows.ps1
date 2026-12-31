param([Parameter(Mandatory)][string]$Runs,[Parameter(Mandatory)][string]$OutputFile)
$ErrorActionPreference='Stop'
$rows=foreach($name in $Runs.Split(',')){
    if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use local run names'}
    $files=Get-ChildItem "$PSScriptRoot\runs\$name\window-*\windows.csv" -File
    if(!$files){throw "No comparisons in $name"}
    foreach($file in $files){
        $lines=@(Import-Csv $file.FullName|Sort-Object {[int]$_.trial})
        if(!$lines.Count -or $lines.Count%2){throw "Incomplete $file"}
        $baseline=$candidate=$changed=0
        for($i=0;$i -lt $lines.Count;$i+=2){
            $old=$lines[$i];$new=$lines[$i+1]
            if([int]$old.trial -ne $i -or [int]$new.trial -ne ($i+1) -or $old.second -ne '-1' -or $new.second -ne '-1'){throw "Expected paired trials $file"}
            foreach($key in 'x','y','windows'){if($old.$key -ne $new.$key){throw "State mismatch in $file"}}
            $baseline+=[int]$old.win
            $candidate+=[int]$new.win
            if($old.action -ne $new.action){$changed++}
        }
        [pscustomobject]@{run=$name;frame=$file.Directory.Name;pairs=$lines.Count/2;old=$baseline;new=$candidate;changed=$changed}
    }
}
$rows|Export-Csv -NoTypeInformation -Encoding ASCII -Path $OutputFile
foreach($field in 'pairs','old','new','changed'){"$field "+($rows|Measure-Object $field -Sum).Sum}
"improved "+@($rows|Where-Object {$_.new -gt $_.old}).Count
"regressed "+@($rows|Where-Object {$_.new -lt $_.old}).Count
