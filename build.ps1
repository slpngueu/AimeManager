param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$net="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("/r:$net\WPF\PresentationCore.dll","/r:$net\WPF\PresentationFramework.dll","/r:$net\WPF\WindowsBase.dll","/r:System.Xaml.dll","/r:System.Web.Extensions.dll")
$build=@('/nologo','/optimize+','/resource:src\Main.xaml,Main.xaml','src\App.cs','src\Store.cs')+$refs
& "$net\csc.exe" /target:winexe /out:app\AimeManager.exe @build
if($LASTEXITCODE){throw 'Build failed'}
if($Test){
    $testExe=Join-Path $env:TEMP ("AimeTest-"+[guid]::NewGuid()+".exe")
    & "$net\csc.exe" /target:exe /main:Tests "/out:$testExe" @build src\Tests.cs
    if($LASTEXITCODE){throw 'Test build failed'}
    & $testExe
    if($LASTEXITCODE){throw 'Checks failed'}
    Remove-Item -LiteralPath $testExe
}
$stage=New-Item -ItemType Directory -Path (Join-Path $env:TEMP ("AimeRelease-"+[guid]::NewGuid()))
Copy-Item -LiteralPath 'app\AimeManager.exe','app\使用说明.txt' -Destination $stage.FullName
$cfg=Get-Content -LiteralPath app\config.json -Raw | ConvertFrom-Json
$cfg.aimeFilePath='..\HDD\bin\DEVICE\aime.txt'
$cfg | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $stage.FullName 'config.json') -Encoding UTF8
$toolsDir=New-Item -ItemType Directory -Path (Join-Path $stage.FullName 'kjfs')
Copy-Item -LiteralPath 'kjfs\创建桌面快捷方式.bat','kjfs\001.jpg','kjfs\001.ico' -Destination $toolsDir.FullName
Compress-Archive -Path (Join-Path $stage.FullName '*') -DestinationPath AimeManager-v1.1.zip -Force
