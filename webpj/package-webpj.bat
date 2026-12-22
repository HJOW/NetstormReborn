@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
rem webpj 배포 ZIP을 만든다. 첫 인수는 저장 파일 경로, 둘째 인수는 full(전체) 또는 slim(축소)이며 생략하면 입력받는다.
rem 사용법: webpj\package-webpj.bat ["D:\배포\NetstormWeb.zip" [full^|slim]]
if "%~1"=="" (
  powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-webpj.ps1"
) else if "%~2"=="" (
  powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-webpj.ps1" -OutputFile "%~1"
) else (
  powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-webpj.ps1" -OutputFile "%~1" -Mode "%~2"
)
exit /b %errorlevel%
