param(
    [Parameter(Mandatory)][string]$Folder,
    [Parameter(Mandatory)][string]$NetworkFolder,
    [ValidateRange(1,1000)][int]$Rounds=4,
    [ValidateRange(100,12000)][int]$Frames=8400
)
$ErrorActionPreference='Stop'
$root=New-Item -ItemType Directory -Path $Folder
$source=(Resolve-Path $NetworkFolder).Path
$base=New-Item -ItemType Directory "$root\previous"
$next=New-Item -ItemType Directory "$root\candidate"
Copy-Item "$PSScriptRoot\results\watch.csv" $root.FullName
Copy-Item "$PSScriptRoot\results\network\risk.txt" $base.FullName
Copy-Item "$source\risk.txt" $next.FullName
foreach($dest in $base,$next){
    Copy-Item "$source\strength.txt" $dest.FullName
    if(Test-Path "$source\by-layout.csv"){
        # Share multipliers only. Per-level model overrides would replace the networks under test.
        Get-Content "$source\by-layout.csv"|ForEach-Object {($_.Split(',')[0..1]) -join ','}|Set-Content "$dest\by-layout.csv" -Encoding ASCII
    }
}
foreach($i in 1..$Rounds){
    foreach($level in 6,7){
        if(Test-Path "$root\STOP"){return}
        $path="$root\round-$i-level-$level"
        $order=@()
        if(($i+$level)%2 -eq 0){$order+='-Reverse'}
        powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\run.ps1" -Level $level -Frames $Frames -Folder $path -Model "$root\watch.csv" -Compare "$root\watch.csv" -NetworkFolder $next.FullName -CompareNetworkFolder $base.FullName @order | Out-Null
        if($LASTEXITCODE){throw "Trial failed in $path"}
        $pair=Import-Csv "$path\pair.csv"
        if($pair.Count -ne 2 -or $pair[0].pink -ne $pair[1].pink){throw "Mismatched positions in $path"}
        $pair|Select-Object @{n='round';e={$i}},*|Export-Csv "$root\matches.csv" -NoTypeInformation -Append -Encoding ASCII
        Write-Output "Level $level round $i $($pair[0].policy) $($pair[0].result) $($pair[1].policy) $($pair[1].result)"
    }
}
