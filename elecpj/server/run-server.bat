@echo off
chcp 65001 >nul
setlocal
rem 게임 없이 로컬 서버만 실행한다. 설치된 Node.js(22.13 이상 또는 24 이상)가 필요하다.
rem 사용: run-server.bat [--port 6800] [--broadcast-port 8998] [--user-data 폴더]   끝내기: stop 입력 또는 Ctrl+C
rem 배포 ZIP에서는 Netstorm.exe 옆에, 저장소와 소스코드 배포판에서는 elecpj\server 안에 있다. (2026-12-25 E3014, EL-15-06)
set "SCRIPT=%~dp0resources\app\server\netstorm-server.cjs"
if not exist "%SCRIPT%" set "SCRIPT=%~dp0netstorm-server.cjs"
where node >nul 2>nul
if errorlevel 1 (
  echo Node.js를 찾지 못했습니다. https://nodejs.org 에서 설치한 뒤 다시 실행하십시오.
  echo Node.js was not found. Install it from https://nodejs.org and run this file again.
  if "%~1"=="" pause
  exit /b 1
)
node "%SCRIPT%" %*
set "CODE=%errorlevel%"
if not "%CODE%"=="0" if "%~1"=="" pause
exit /b %CODE%
