@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul
set "DIST=%~dp0dist"
set "TOOL=%~dp0tools\clean-outputs.ps1"
if not exist "%TOOL%" (echo Missing: "%TOOL%"& exit /b 1)
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%TOOL%" %*
set "CODE=%errorlevel%"
if not "%CODE%"=="10" if not "%CODE%"=="11" exit /b %CODE%
for /f "eol=: delims=" %%I in ('dir /a:d /b "%DIST%" 2^>nul') do rd /s /q "\\?\%DIST%\%%I"
for /f "eol=: delims=" %%I in ('dir /a:-d /b "%DIST%" 2^>nul') do del /f /q /a "\\?\%DIST%\%%I"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%TOOL%" dist-result %CODE%
exit /b %errorlevel%

rem 위의 실행부는 영문만 쓴다. 한글이 섞이면 명령 해석기가 줄을 잘못 끊어 읽을 수 있어서, 설명은 실행이 끝난 이 아래에 둔다.
rem
rem 디스크 용량을 확보하려고 다시 만들 수 있는 파일(배포판, 빌드 산출물)을 지운다. 지우기 전에 목록과 크기를 보이고 확인을 받는다.
rem 사용법: clean.bat [list, dist, old, artifacts, build, all 가운데 하나] [/y]
rem   (없음)    메뉴에서 고른다. 빈 값을 입력하면 취소한다.
rem   list      지우지 않고 대상과 크기만 보여 준다.
rem   dist      배포판 폴더 dist 안의 모든 파일을 지운다. 앞으로 만드는 배포판은 이 폴더에 둔다.
rem   old       extracted, elecpj\out 등에 흩어진 예전 배포판(압축 파일과 압축을 푼 폴더)을 지운다.
rem   artifacts extracted에 쌓인 시험용 .NET 빌드 산출물(bin, obj)을 지운다.
rem   build     개발용 빌드(cpppj\build, dotnetpj의 bin과 obj, elecpj\app\dist)를 지운다. 지운 뒤에는 다시 빌드해야 한다.
rem   all       dist, old, artifacts를 지운다. build는 포함하지 않는다.
rem   /y        확인 질문을 건너뛴다.
rem
rem 실행 순서: 도구(tools\clean-outputs.ps1)가 메뉴와 확인, old·artifacts·build 삭제를 맡는다.
rem 도구가 10(또는 다른 묶음에서 실패가 있었으면 11)을 돌려주면 dist 삭제가 승인된 것이다. 그때 두 for 문이 dist 안의 폴더와 파일을 차례로 지우고 dist 폴더 자체는 남긴다.
rem rd는 연결 폴더(정션)를 따라가지 않고 연결만 끊는다. 마지막으로 도구가 dist가 비었는지 확인해 알린다.
rem 원본 게임, Git이 관리하는 파일, extracted\evidence, extracted\refined와 비교용 자료는 지우지 않는다. (2026-12-30 신규)
