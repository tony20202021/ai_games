param([string]$BaselineNet,[switch]$OnlineWindows,[switch]$DelaySweep,[string]$ShelfRoutes,[string]$FitRoutes,[switch]$RecordMoves,[string]$CandidateNet,[switch]$Guide,[switch]$UsePairs,[ValidateRange(0,240)][int]$RoomHold=0,[switch]$AvoidHound,[switch]$Evade,[switch]$TraceBins,[switch]$Dodge,[switch]$ValidateBins,[switch]$Route,[switch]$Landing,[switch]$NeuralWindows,[switch]$UseBins,[ValidateRange(0,180)][int]$EdgeHold=0,[switch]$TestBins,[ValidateRange(0,60)][int]$Tracks=0,[switch]$Maneuvers,[string]$Series,[string]$WindowBatch,[string]$ReplayDive,[switch]$CompareRoom,[ValidateSet("cheese","hearts","bird","shelf","dogs","street","aquarium")][string]$LearnRoom,[ValidateRange(0,10000)][int]$Rounds=6,[int]$Seed=481,[string]$Policies,[string]$Practice,[switch]$Compact,[switch]$Collect,[switch]$Watch,[switch]$Train,[ValidateRange(1,100)][int]$Trials=5,[ValidateRange(1,1000000)][int]$Frames=2400,[string]$Folder,[string]$Model)
$ErrorActionPreference='Stop'
function Resolve-CatInput([string]$Path,[switch]$Optional) {
    # Preserve caller-relative paths and also support the examples shipped with cat.
    $clean=$Path.TrimEnd('\','/')
    if($Path -eq [IO.Path]::GetPathRoot($Path)){$clean=$Path}
    if(!(Test-Path -LiteralPath $clean) -and ![IO.Path]::IsPathRooted($clean)){
        $localPath=Join-Path $PSScriptRoot $clean
        if(Test-Path -LiteralPath $localPath){$clean=$localPath}
    }
    if($Optional -and !(Test-Path -LiteralPath $clean)){return $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Path)}
    (Resolve-Path -LiteralPath $clean -ErrorAction Stop).ProviderPath
}
if($Watch -and $Train){throw 'Use either -Watch or -Train'}
$shared=Join-Path $PSScriptRoot '..\shared'
. "$shared\core.ps1"
$local="$PSScriptRoot\local"
$game="$local\game"
New-Item -ItemType Directory -Force $game|Out-Null
if(!(Test-Path "$game\CAT.EXE")){
    $source=@('C:\games\cat\CAT.EXE',"$HOME\D-Fend Reloaded\VirtualHD\Alley Cat\CAT.EXE")|Where-Object {Test-Path $_}|Select-Object -First 1
    if(!$source){throw 'Put Alley Cat CAT.EXE in cat\local\game'}
    Copy-Item -LiteralPath $source -Destination $game
}
if(!$Folder){$Folder="$PSScriptRoot\runs\$(Get-Date -Format yyyyMMdd-HHmmss-fff)"}
$dir=New-Item -ItemType Directory $Folder
if(!$Model){$Model="$PSScriptRoot\results\opening.txt"}
Add-Type -Path "$shared\Core.cs","$shared\FrameWindow.cs","$PSScriptRoot\Cat.cs","$PSScriptRoot\Practice.cs","$PSScriptRoot\RoomStudy.cs","$PSScriptRoot\Tank.cs","$PSScriptRoot\Motion.cs","$PSScriptRoot\Bird.cs","$PSScriptRoot\Hearts.cs","$PSScriptRoot\Windows.cs","$PSScriptRoot\Dogs.cs","$PSScriptRoot\Series.cs","$PSScriptRoot\Shelf.cs","$PSScriptRoot\ShelfRoute.cs","$PSScriptRoot\Maneuvers.cs","$PSScriptRoot\Tracks.cs","$PSScriptRoot\Bins.cs","$PSScriptRoot\StreetStudy.cs","$PSScriptRoot\WindowNet.cs","$PSScriptRoot\Online.cs","$shared\ActionValues.cs" -ReferencedAssemblies System.Drawing,System.Windows.Forms
if($FitRoutes){
    $steps=[Cat]::FitRoutes((Resolve-CatInput $FitRoutes),"$($dir.FullName)\routes.csv")
    Write-Output "Saved $steps shelf movements"
    return
}
if($ShelfRoutes){[Cat]::RoutesFile=(Resolve-CatInput $ShelfRoutes)}
Initialize-GameCore
if($Collect -and ($Watch -or $Train)){throw "Collection requires headless play"}
if($RecordMoves -and (!$Series -or $LearnRoom -ne "shelf")){throw "Use -RecordMoves with -Series and -LearnRoom shelf"}
[Cat]::RecordMoves=[bool]$RecordMoves
if($Guide){$UsePairs=$true}
[Cat]::Guide=[bool]$Guide
[Cat]::UsePairs=[bool]$UsePairs
if($ValidateBins){$Route=$true}
if($Landing -and $Route){throw "Choose one bin experiment"}
if($OnlineWindows -and ($Train -or $Series -or $Practice -or $WindowBatch -or $TestBins -or $Maneuvers)){throw "Online learning needs a continuous game"}
[Cat]::OnlineWindows=[bool]$OnlineWindows
[Cat]::OnlineSeed=$Seed
if($OnlineWindows -or $NeuralWindows -or ($Watch -and !$PSBoundParameters.ContainsKey("NeuralWindows"))){[Cat]::WindowModel="$PSScriptRoot\results\window-net-v2\tuned.net"}
if($BaselineNet -and (!$CandidateNet -or !$CompareRoom)){throw "A baseline needs -CandidateNet and -CompareRoom"}
if($CandidateNet){
    $candidate=(Resolve-CatInput $CandidateNet)
    if($CompareRoom){
        if(!$WindowBatch -and $LearnRoom -ne "street"){throw "Compare window models with -WindowBatch or -LearnRoom street"}
        [Cat]::WindowModel="$PSScriptRoot\results\window-net\windows.net"
        if($BaselineNet){[Cat]::WindowModel=Resolve-CatInput $BaselineNet}
        [Cat]::Challenger=$candidate
    }else{[Cat]::WindowModel=$candidate}
}
if($RoomHold -and $Tracks){throw "Select either -Tracks or -RoomHold"}
[Cat]::RoomHold=$RoomHold
[Cat]::AvoidHound=[bool]$AvoidHound
[Cat]::UseBins=$UseBins -or $UsePairs
[Cat]::EdgeHold=$EdgeHold
[Cat]::Tracks=$Tracks
[Cat]::Collect=[bool]$Collect
[Cat]::Compact=[bool]$Compact
if($CompareRoom -and !$LearnRoom -and !$WindowBatch -and !$Evade){throw 'Use -CompareRoom with -LearnRoom'}
if($ReplayDive -and (!$Practice -or $LearnRoom)){throw 'Use -ReplayDive with -Practice only'}
if($LearnRoom -and !$Practice -and !$Series){throw 'Use -LearnRoom with a local -Practice checkpoint'}
if(!$Policies){$Policies="$PSScriptRoot\results\rooms"}
[Cat]::Policies=Resolve-CatInput $Policies -Optional
if($TestBins -and !$Practice){[Cat]::TestBins($local,$dir.FullName,$Trials,[bool]$Landing,[bool]$Route,[bool]$ValidateBins,"");return}
if($Series){
    if($LearnRoom -notin 'hearts','cheese','shelf','bird' -or $Practice -or $WindowBatch -or $Train -or $Watch -or $Collect){throw 'Use -Series with -LearnRoom hearts, cheese, shelf or bird'}
    $files=foreach($name in $Series.Split(',')){
        if($name -notmatch '^[a-zA-Z0-9_-]+$'){throw 'Use local run names only'}
        $matchesForRoom=@(Get-ChildItem -LiteralPath "$PSScriptRoot\runs\$name" -Filter "$LearnRoom-*.gz" -File)
        if(!$matchesForRoom.Count){throw "No $LearnRoom checkpoints in $name"}
        $matchesForRoom.FullName
    }
    $files=@($files|Sort-Object -Unique)
    if($files.Count -lt 2){throw 'Use at least two practice starts'}
    [Cat]::Series($local,$dir.FullName,[string[]]$files,$LearnRoom,$Rounds,$Seed,[bool]$CompareRoom)
    return
}
if($WindowBatch){
    if($Train -or $Watch -or $Collect -or $Practice -or $LearnRoom){throw 'Use -WindowBatch on its own'}
    $path=(Resolve-CatInput $WindowBatch)
    if(!$path.StartsWith("$PSScriptRoot\runs\",[StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $path -PathType Container)){throw 'Only local training folders under runs are supported'}
    [Cat]::StudyWindow($local,$dir.FullName,$path,$Rounds,$Seed,[bool]$CompareRoom)
    return
}
if(($Dodge -or $TraceBins -or $Evade -or $DelaySweep) -and !$Practice){throw "Specify a street checkpoint"}
if($Practice){
    if($Train -or $Watch -or ($Collect -and !$TestBins)){throw 'Use practice on its own'}
    $path=(Resolve-CatInput $Practice)
    if(!$path.StartsWith("$PSScriptRoot\runs\",[StringComparison]::OrdinalIgnoreCase) -or $path -notlike '*.gz'){throw 'Only local training checkpoints under runs are supported'}
    if($TestBins){[Cat]::TestBins($local,$dir.FullName,$Trials,[bool]$Landing,[bool]$Route,[bool]$ValidateBins,$path);return}
    if($DelaySweep){[Cat]::SweepEscape($local,$dir.FullName,$path,$Trials);return}
    if($Evade -and $CompareRoom){[Cat]::AvoidHound=$true;[Cat]::CompareEscape($local,$dir.FullName,$path,$Trials);return}
    if($Evade){[Cat]::Evade($local,$dir.FullName,$path,$Trials);return}
    if($TraceBins -or $Dodge){[Cat]::StreetStudy($local,$dir.FullName,$path,[bool]$Dodge);return}
    if($Maneuvers){[Cat]::Maneuvers($local,$dir.FullName,$path);return}
    if($ReplayDive){[Cat]::ReplayDive($local,$dir.FullName,$path,(Resolve-CatInput $ReplayDive));return}
    if($LearnRoom -eq 'dogs'){
        [Cat]::StudyDogs($local,$dir.FullName,$path,$Rounds,$Seed,[bool]$CompareRoom)
        return
    }
    if($LearnRoom -eq 'street'){
        [Cat]::StudyWindow($local,$dir.FullName,$path,$Rounds,$Seed,[bool]$CompareRoom)
        return
    }
    if($LearnRoom -eq 'aquarium'){
        [Cat]::TrainTank($local,$dir.FullName,$path,$Rounds,$Seed,[bool]$CompareRoom)
        return
    }
    if($LearnRoom){[Cat]::Learn($local,$dir.FullName,$path,$LearnRoom,$Rounds,$Seed,[bool]$CompareRoom);return}
    [Cat]::Practice($local,$dir.FullName,$path)
    return
}
if($Maneuvers){[Cat]::Maneuvers($local,$dir.FullName,"");return}
[Cat]::Run($local,$dir.FullName,[bool]$Watch,[bool]$Train,$Trials,$Frames,(Resolve-CatInput $Model -Optional))
