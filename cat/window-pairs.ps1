function Measure-CatWindowPair([IO.FileInfo]$file,[string]$name){
    $lines=@(Import-Csv $file.FullName|Sort-Object {[int]$_.trial})
    if(!$lines.Count -or $lines.Count%2){throw "Incomplete $file"}
    $baseline=$candidate=$changed=0
    for($i=0;$i -lt $lines.Count;$i+=2){
        $old=$lines[$i];$new=$lines[$i+1]
        if([int]$old.trial -ne $i -or [int]$new.trial -ne ($i+1) -or $old.second -ne '-1' -or $new.second -ne '-1'){throw "Expected paired trials $file"}
        if($old.win -notin '0','1' -or $new.win -notin '0','1'){throw "Missing outcome in $file"}
        foreach($key in 'x','y','windows'){if($old.$key -ne $new.$key){throw "State mismatch in $file"}}
        $baseline+=[int]$old.win
        $candidate+=[int]$new.win
        if($old.action -ne $new.action){$changed++}
    }
    [pscustomobject]@{run=$name;frame=$file.Directory.Name;pairs=$lines.Count/2;old=$baseline;new=$candidate;changed=$changed}
}
