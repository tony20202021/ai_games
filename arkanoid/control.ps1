. "$PSScriptRoot\game.ps1" status | Out-Null
if (!$proc) {throw 'Start game first'}
Add-Type -AssemblyName System.Drawing
if (!('ArcWindow' -as [type])) {
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class ArcWindow {
 [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd,IntPtr dc,int flags);
 [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd,out Rect r);
 [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hwnd,int msg,int vk,int lp);
 public struct Rect {public int x,y,w,h;}
}
"@
}
function Get-GameFrame([switch]$Field) {
    $proc.Refresh()
    $hw=$proc.MainWindowHandle
    $r=New-Object ArcWindow+Rect
    if (!$hw -or ![ArcWindow]::GetClientRect($hw,[ref]$r)) {throw 'Window unavailable'}
    if ($r.w -ne 640 -or $r.h -ne 400) {throw 'Expected DOSBox window at 640x400'}
    $b=New-Object Drawing.Bitmap 640,400
    try {
        $g=[Drawing.Graphics]::FromImage($b)
        try {
            $dc=$g.GetHdc()
            try {if (![ArcWindow]::PrintWindow($hw,$dc,3)) {throw 'Capture failed'}}
            finally {$g.ReleaseHdc($dc)}
        } finally {$g.Dispose()}
        if ($Field) {
            return $b.Clone([Drawing.Rectangle]::new(78,14,356,386),$b.PixelFormat)
        }
        return $b
    } catch {$b.Dispose(); throw}
    finally {if ($Field) {$b.Dispose()}}
}
function Get-PaddleX {
    $b=Get-GameFrame
    try {
        $start=-1
        for ($x=78; $x -lt 434; $x+=2) {
            if ($b.GetPixel($x,356).ToArgb() -eq -1) {
                if ($start -lt 0) {$start=$x}
            } elseif ($start -ge 0) {
                if ($x-$start -ge 40) {return ($x+$start)/2}
                $start=-1
            }
        }
        if ($start -ge 0 -and 434-$start -ge 40) {return (434+$start)/2}
    } finally {$b.Dispose()}
}
function Send-GameKey([ValidateSet('left','right','space')]$Key,[ValidateRange(1,5000)][int]$Milliseconds=100) {
    $vk,$scan=@{left=37,331;right=39,333;space=32,57}[$Key]
    $proc.Refresh()
    $hw=$proc.MainWindowHandle
    $lp=1+($scan -shl 16)
    if (!$hw -or ![ArcWindow]::PostMessage($hw,256,$vk,$lp)) {throw 'Key down failed'}
    try {Start-Sleep -Milliseconds $Milliseconds}
    finally {
        if (![ArcWindow]::PostMessage($hw,257,$vk,($lp -bor 0xc0000000))) {throw 'Key up failed'}
    }
}
function Save-GameFrame([switch]$Field) {
    $b=Get-GameFrame -Field:$Field
    try {
        $file=if ($Field) {'field.png'} else {'frame.png'}
        $b.Save("$PSScriptRoot\$file",[Drawing.Imaging.ImageFormat]::Png)
        "$PSScriptRoot\$file"
    } finally {$b.Dispose()}
}
