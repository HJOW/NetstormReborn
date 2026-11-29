# 제품1387 배포 ZIP 갱신과 정적 검증 — 단위1388

2026-11-29, HJOW-Athlon. 사용자 goal로 cpppj 남은 작업을 재개했으며 플레이 테스트는 제외했다. AGENTS.md·LEFT_JOBS.md·LEFT_JOBS.dotnetpj.md를 확인했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 재디컴파일·원문 변경은 없다. 제품 실행 코드는 변경하지 않았고 제품1387/11.01을 유지한다.

## 결과

배포 ZIP: `extracted/cpp-final-1388/NetstormReborn-11.01-cpppj.zip`

- 크기: **206,027,561바이트**.
- ZIP SHA-256: `df74f70da39c0c8d4ae74995c9ef8d69124e295e0c174cacebac4dd2c27fd94c`.
- Netstorm.exe SHA-256: `a6ec6cb839b0f6dbbd14b9932639b6550dcdb42fbcf3d9e5c78b66cdda734b65`(제품1387 기준값과 일치).
- R.exe SHA-256: `64ec049d2cfceb8fba0d020b840e00daf73d1e70fb71324b091471dcf5d9aaa6`.
- 제품 소스 커밋: `738ac924d8a7c22bf7d92d078837f829440239f1`.

ZIP1378 이후의 정지 커서 판정1382·Tutorial6 가격/난이도 제한1383·1280 해상도 정책1384·생산 격자 수명1386·스커미시 선택 아이콘1387을 포함한다. 저장된 설정·진행 상태 파일은 넣지 않았다.

## 배포 안내 교정

`cpppj/package-cpppj.ps1`이 생성하는 한/영 README.txt에 옛 FSR 입력1920×1080, 한국어44본문, 일본어 안내 누락과 LAN 미검증 문구가 남아 있었다. 현행 동작에 맞춰 다음을 바로잡았다.

- 기본 최대/FSR 입력은 네 화면비의1280×720·800·960·1024이며 FSR 출력은 같은 화면비의1920·2560·3840 폭이다. FSR 출력기가 준비된 경우에만 고해상도가 노출되고 자동으로 FSR을 켠다.
- 한국어·일본어 번역표와 언어별 공식43본문, 외부 글꼴/라이선스를 안내한다.
- 로컬 TCP/IP와 재빌드 R.exe 지원, 기존 참가자 ID 복구, 새 ID 중도 참가 미지원 및 남은 사용자 확인 범위를 설명한다.

압축 당시 BUILD_INFO의 저장소 HEAD는 `e74bf160b`이며 안내문 수정이 미커밋인 상태라고 명시돼 있다. 실제 패키징 스크립트 SHA-256 `4b4a30cef36eb4ed8d9411d6b796134dac3d10b2a5b2416a70cc12dc89fb8a6e`와 BUILD_INFO 전문을 [검증 JSON](../../cpppj/final-package-1388-20261129.json)에 보존했다. 게임·서버 해시는 BUILD_INFO·ZIP·현재 빌드 산출물에서 모두 같다.

## 검증

- 최대4병렬 Release `NetstormCpp`·`NetstormRoot` 빌드 종료0. 실행 파일 해시는 제품1387에서 바뀌지 않았다. 빌드 중 제품 소스는 수정하지 않았다.
- PowerShell 구문 검사 통과, `package-cpppj.ps1 -NoBuild` 종료0.
- 기존 `tools/verify_cpp_package.py` 전수 검사 종료0. CRC·원천 SHA-256·필수 번역/글꼴/라이선스·금지 상태 파일·실행 파일의 글꼴 시그니처를 확인했다. 원천1,473·생성 안내4·VC 런타임3, 총**1,480항목**이며 누락·불명·불일치0이다.
- 대소문자 구분 없는 항목 중복0·잘못된 ZIP 경로0. 압축 해제**1,480파일/246,004,109바이트**의 개수·크기와 모든 파일의 SHA-256이 ZIP과 일치했다.
- 최상위 EXE2·DLL4의 PE 머신은 모두AMD64(0x8664), EXE 두 개의 파일 버전은11.1.0.0이다. 일반/지연 임포트에서 VC 런타임 동봉 여부와 현재 Windows 시스템 DLL 존재를 확인했고 API-set 이름은 시스템 계약으로 구분했다. 누락0이며 다른 Windows 버전의 실제 로더 실행을 검증한 결과는 아니다.
- Netstorm.exe의 원본 아이콘 그룹102·144/이미지1·2, 언어1033의 네 리소스가 원본 바이트와 일치했다. 탐색기 표시 관찰을 대신하지 않는다.
- 원본/CD·기존 C++ fixture·AGENTS.md·README.md 보호**2,810파일**의 이름/내용 해시가 전후 같다. 기존 사용자 저장소도 열지 않았다.

게임·GUI·플레이 프로세스는 **0회** 실행했다. 새 ZIP의 실제 GUI 종료/플레이·자연 완주·실물 LAN·다른 모니터/DPI/Windows11·ARM·탐색기 표시는 미검증으로 유지한다. 기존 M8 관문1327·일본어 관문1362·ZIP1378 GUI·LAN1380의 과거 결과를 이번 결과로 세지 않는다. CD10.72·D8 선명도·QuickJS 추가 연동·보간 보류도 유지한다.

## 재현 명령과 원시

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj/package-cpppj.ps1 extracted/cpp-final-1388/NetstormReborn-11.01-cpppj.zip -NoBuild
python -X utf8 tools/verify_cpp_package.py extracted/cpp-final-1388/NetstormReborn-11.01-cpppj.zip --extract extracted/cpp-final-1388/unpacked --json extracted/cpp-final-1388/package-verification.json
```

압축 해제 대상은 빈 폴더여야 한다. 원시는 `extracted/cpp-final-1388/`의 `build.log`·`package.log`·`verify.log`·`package-verification.json`·`static-extra.json`·`protected-before.json`·`protected-after.json`과 `unpacked/`이다. ZIP과 원시는 Git 제외이며 집계만 위 JSON에 기록했다. 다른 채팅의 DN/WB 변경·stage와 저장소 설정은 건드리지 않았다.
