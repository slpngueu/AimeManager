@echo off
setlocal DisableDelayedExpansion
chcp 65001 >nul
title Aime Manager 1.1
pushd "%~dp0" || goto failed
echo 正在编译 Aime Manager、运行测试并生成分发包，请稍候...
powershell.exe -NoLogo -NoProfile -NonInteractive -File ".\build.ps1" -Test
if errorlevel 1 goto build_error
echo.
echo 编译和测试成功，已生成以下文件
echo   "%CD%\app\AimeManager.exe"
echo   "%CD%\AimeManager-v1.1.zip"
popd
pause
exit /b 0

:build_error
popd
:failed
echo.
echo 编译失败，请查看上方报错。如果程序正在运行，请先关闭再重试。
pause
exit /b 1
