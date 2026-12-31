param(
    [ValidateRange(1,1000)][int]$Episodes=2,
    [ValidateRange(1,3600)][int]$Seconds=15,
    [ValidateRange(0,2000000000)][int]$Seed=1,
    [ValidateRange(1,4)][int]$Step=2,
    [ValidateSet('Learn','FineTune','Evaluate','Strategy','TrainStrategy')][string]$Mode='Evaluate',
    [ValidateRange(0,19)][int]$ContactTraining=0,[string]$ContactModel,[switch]$FinishThird,
    [string]$ServeTargets,
    [switch]$ColdStart,[switch]$CompareThird,[ValidateRange(0,1000)][int]$Train=0,
    [switch]$CompareStairs,[string]$ModelPath,[string]$ShotWeights,[string]$Folder
)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess) {throw 'Use 64-bit Windows PowerShell'}
if ($ColdStart -and (!$Train -or $ShotWeights)) {throw "Use -ColdStart with -Train and without -ShotWeights"}
if ($CompareThird -and $CompareStairs) {throw "Select one board"}
if ($Train -and (!$CompareThird -or $Episodes+$Train -gt 32)) {throw "Use -CompareThird and at most 32 total starts"}
if (($CompareThird -or $CompareStairs) -and $Mode -ne "Strategy") {throw "Use board comparisons with -Mode Strategy"}
if ($FinishThird -and !$ContactModel -and !$ContactTraining) {throw 'Use -FinishThird with contact trials'}
if (($ContactTraining -or $ContactModel) -and (!$CompareThird -or $Train -or $ShotWeights -or $ServeTargets -or $ContactTraining+$Episodes -gt 20)) {throw 'Use -CompareThird with at most 20 combined contact training and evaluation starts'}
$aims=$null
if ($ServeTargets) {
    if (!$CompareThird -or $Train -or $ShotWeights) {throw 'Use -ServeTargets with -CompareThird and the reference shot model'}
    [int[]]$aims=$ServeTargets.Split(',')
    if ($aims -notcontains 129 -or $aims.Count -lt 2 -or @($aims | Sort-Object -Unique).Count -ne $aims.Count) {throw 'Use distinct targets including 129'}
    if ($Episodes -lt 3 -or $Episodes -gt 20) {throw 'Use 3 to 20 serve delays'}
    foreach ($aim in $aims) {if ($aim -lt 104 -or $aim -gt 406) {throw 'Invalid paddle target'}}
}
$root=Split-Path $PSScriptRoot -Parent
$local="$PSScriptRoot\local"
$dll="$local\dosbox_pure_libretro.dll"
$hash='67C29CD7F8FF9F473DAA6D8E7A5A537F9E0EB2AB9E6CEF66248F28DBA3EC8AF2'
if (!(Test-Path $dll)) {
    New-Item -ItemType Directory -Force $local |Out-Null
    $url='https://buildbot.libretro.com/nightly/windows/x86_64/latest/dosbox_pure_libretro.dll.zip'
    curl.exe -fsSL $url -o "$local\core.zip"
    if ($LASTEXITCODE) {throw 'Could not download DOSBox Pure'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead("$local\core.zip")
    try {[IO.Compression.ZipFileExtensions]::ExtractToFile($zip.GetEntry('dosbox_pure_libretro.dll'),$dll)}
    finally {$zip.Dispose()}
}
if ((Get-FileHash $dll).Hash -ne $hash) {throw 'Core version differs from tested build. Check the release before changing the pinned hash.'}
$game="$HOME\D-Fend Reloaded\VirtualHD\ARCANOID\ARKANOID.EXE"
if (!(Test-Path "$local\game\ARKANOID.EXE")) {
    New-Item -ItemType Directory -Force "$local\game" |Out-Null
    Copy-Item -LiteralPath $game -Destination "$local\game"
}
if (!$Folder) {$Folder=Join-Path $root ('runs\fast-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))}
$dir=New-Item -ItemType Directory -Path $Folder
$folder=$dir.FullName
"Results: $folder"
if (!$ModelPath) {$ModelPath="$root\rl.bin"}
if ($ContactModel) {Copy-Item -LiteralPath $ContactModel -Destination "$folder\contact.bin"}
if (($Train -or $ServeTargets -or $ContactTraining -or $ContactModel) -and !$ShotWeights) {$ShotWeights="$root\results\curriculum\candidate.bin"}
if (!$ShotWeights) {$ShotWeights="$root\strategy\shots.bin"}
Copy-Item -LiteralPath $ModelPath -Destination "$folder\weights.bin"
if ($ColdStart) {[IO.File]::WriteAllBytes("$folder\shots.bin",(New-Object byte[] (24*8)))}
elseif ($Mode -like '*Strategy') {Copy-Item -LiteralPath $ShotWeights -Destination "$folder\shots.bin"}
Add-Type -Path "$PSScriptRoot\Core.cs","$PSScriptRoot\FastRunner.cs","$PSScriptRoot\Contacts.cs","$root\Tracker.cs","$root\boss\BossDodge.cs","$root\Policy.cs","$root\strategy\ShotPolicy.cs" -ReferencedAssemblies System.Drawing
$opener=$null
$refModel=$null
$board=2
if ($CompareThird) {$board=3}
if ($CompareStairs -or $CompareThird) {
    $opener="$root\results\curriculum\candidate.bin"
    $refModel=$opener
}
if ($ContactModel -and !$ContactTraining) {$contactMode=-1} else {$contactMode=$ContactTraining}
[FastRunner]::Batch($local,$folder,"$folder\weights.bin","$folder\shots.bin",$Mode,$Episodes,$Seconds,$Seed,$Step,$opener,$refModel,$board,$Train,$aims,$contactMode,$FinishThird.IsPresent,"$root\results\boss-timing\policy.csv")
