@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
rem 전체 서브프로젝트의 소스 배포본을 만든다. 인자를 생략하면 저장 디렉토리를 입력받는다.
rem 사용법: package-source.bat 또는 package-source.bat "D:\배포\NetstormReborn-source"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\package-source.ps1" %*
exit /b %errorlevel%
