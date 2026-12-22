@echo off
rem dotnetpj 소스코드 배포 ZIP을 만든다. 인수로 ZIP 경로를 주거나, 없으면 입력받는다. 2026-12-23 DN 2.395
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-source-dotnetpj.ps1" %*
