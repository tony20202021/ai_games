function Initialize-GameCore {
    if (![Environment]::Is64BitProcess) {throw 'Use 64-bit Windows PowerShell'}
    $local="$PSScriptRoot\local"
    $dll="$local\dosbox_pure_libretro.dll"
    $hash='67C29CD7F8FF9F473DAA6D8E7A5A537F9E0EB2AB9E6CEF66248F28DBA3EC8AF2'
    $old="$PSScriptRoot\..\arkanoid\fast\local\dosbox_pure_libretro.dll"
    if (!(Test-Path $dll) -and (Test-Path $old) -and (Get-FileHash $old).Hash -eq $hash) {
        New-Item -ItemType Directory -Force $local | Out-Null
        Copy-Item -LiteralPath $old -Destination $dll
    }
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
    [Core]::LibraryPath=$local
}
