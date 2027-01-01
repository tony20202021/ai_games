param([string]$Steps='100,200,300')
$ErrorActionPreference='Stop'
. "$PSScriptRoot/setup.ps1"
[Core]::Start($local,'GOOSE.EXE',3000)
try{
 $i=0
 foreach($step in $Steps.Split(',')){
   $pair=$step.Split(':')
   if($pair.Count -eq 2){[Core]::Press([int]$pair[0],$true)}
   [Core]::Tick([int]$pair[-1])
   if($pair.Count -eq 2){[Core]::Press([int]$pair[0],$false)}
   [Core]::Save("$PSScriptRoot/runs/$i.png")
   $i++
 }
}finally{[Core]::Close()}
