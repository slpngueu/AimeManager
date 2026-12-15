@echo off
setlocal DisableDelayedExpansion
set "SELF=%~f0"
powershell.exe -NoProfile -Command "$code = [IO.File]::ReadAllText($env:SELF) -split '(?m)^# PowerShell\r?$',2; & ([scriptblock]::Create($code[1]))"
set "result=%errorlevel%"
pause
exit /b %result%
# PowerShell
$ErrorActionPreference = 'Stop'
$dir = [IO.Path]::GetDirectoryName($env:SELF)
$bin = Join-Path ([IO.Directory]::GetParent($dir).Parent.FullName) 'HDD\bin'
$target = Join-Path $bin 'start.bat'
$jpg = Join-Path $dir '001.jpg'
$ico = Join-Path $dir '001.ico'
foreach ($file in @($target,$jpg)) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing file: $file" }
}
$desktop = [Environment]::GetFolderPath('DesktopDirectory')
$path = Join-Path $desktop 'CHUNITHM Mate.lnk'
$shell = New-Object -ComObject WScript.Shell
$link = $shell.CreateShortcut($path)
if ((Test-Path -LiteralPath $path) -and $link.Description -ne 'CHUNITHM Mate launcher') {
    throw "Please rename the existing shortcut first: $path"
}

# Build a multi-resolution ICO with transparent padding.
Add-Type -AssemblyName System.Drawing
$src = [Drawing.Image]::FromFile($jpg)
$sizes = @(16,24,32,48,64,128,256)
$data = [IO.MemoryStream]::new()
$out = [IO.BinaryWriter]::new($data)
try {
    $out.Write([uint16]0)
    $out.Write([uint16]1)
    $out.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    foreach ($size in $sizes) {
        $bmp = [Drawing.Bitmap]::new($size,$size)
        $g = [Drawing.Graphics]::FromImage($bmp)
        $png = [IO.MemoryStream]::new()
        try {
            $g.InterpolationMode = 'HighQualityBicubic'
            $g.PixelOffsetMode = 'HighQuality'
            $scale = $size / [Math]::Max($src.Width,$src.Height)
            $w = [int]($src.Width * $scale)
            $h = [int]($src.Height * $scale)
            $g.DrawImage($src,[int](($size-$w)/2),[int](($size-$h)/2),$w,$h)
            $bmp.Save($png,[Drawing.Imaging.ImageFormat]::Png)
            $out.Write([byte]($size % 256))
            $out.Write([byte]($size % 256))
            $out.Write([uint16]0)
            $out.Write([uint16]1)
            $out.Write([uint16]32)
            $out.Write([uint32]$png.Length)
            $out.Write([uint32]$offset)
            $next = $data.Position
            $data.Position = $offset
            $out.Write($png.ToArray())
            $offset = $data.Position
            $data.Position = $next
        } finally {
            $png.Dispose()
            $g.Dispose()
            $bmp.Dispose()
        }
    }
    [IO.File]::WriteAllBytes($ico,$data.ToArray())
} finally {
    $src.Dispose()
    $out.Dispose()
}
$link.Description = 'CHUNITHM Mate launcher'
$link.TargetPath = $target
$link.WorkingDirectory = $bin
$link.IconLocation = "$ico,0"
$link.Save()
Write-Host "Shortcut saved: $path"
Write-Host "Icon saved: $ico"
