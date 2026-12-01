@echo off
chcp 65001 >nul
rem Windows ARM64 배포 ZIP을 만든다. 파일명 인수가 없으면 PowerShell에서 입력받는다.
if "%~1"=="" (
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\package-windows.ps1" -Architecture arm64
) else (
  powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\package-windows.ps1" -Architecture arm64 -OutputFile "%~1"
)
exit /b %errorlevel%
