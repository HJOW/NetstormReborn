# 출력 프레임 제품1390 배포 검증 — 단위1391

2026-11-29, HJOW-Athlon. [제품1390](cpp-frame-output-1390-20261129.md)의 기본/향상·완성 화면 보간과1389 해상도별 FSR 자동 전환을 새 ZIP에 담았다. 마지막 디컴파일 PC는 HJOW-Athlon이며 재디컴파일·원문 변경은 없다.

## 배포 파일

- 위치: `extracted/cpp-frame-output-1391/NetstormReborn-11.01-cpppj.zip`.
- 제품 소스/포장 스크립트 커밋: `8e24aa528`.
- 크기: **206,363,737바이트**, SHA-256 `4b2a7cad4063e4bcfb26248588cf2e021ed1bdb3f70786393247fa131320d327`.
- `Netstorm.exe`: `6e02dc94f7516dceebefe80ea3fa9441a855047cd283ec4aeadfe8f63e018310`.
- `R.exe`: `5918b911e6f3417dbdcb33caff1a2750d64c2498f81c8c39950a2113285ea067`.

`Netstorm.exe`·`R.exe`·Smacker/VC 런타임·게임 데이터/원본 CD 영상·외부 글꼴/한일 번역·라이선스·안내·빌드 정보를 포함한다. 저장된 설정/진행 상황은 동봉하지 않는다. 안내문의 옛 FSR 토글 설명을 자동 전환으로 바꾸고 기본/향상 선택과 표시 성능의 경계도 안내했다. 상세 결과는 [검증 JSON](../../cpppj/frame-output-package-1391-20261129.json)에 보존한다.

## 확인 결과

1. `package-cpppj.ps1 -NoBuild` 종료0. 포장 전 제품1390과 서버 Release 빌드는 성공했고 스크립트 구문 오류는0이다.
2. `verify_cpp_package.py` 종료0. **1,480항목**(원천1,473·안내4·런타임3)의 CRC/원천 해시·필수 번역/글꼴/라이선스·금지 상태 파일·EXE 글꼴 시그니처·BUILD_INFO 실행 파일 해시를 확인했다. 누락·불명·불일치·금지 파일은0이다.
3. 새 한글 경로에 압축 해제한 **1,480파일/246,022,557바이트**가 ZIP과 같다. 실행 후에도 이름/파일 SHA-256 전부가 ZIP과 같고 설치 폴더에 상태 파일이 추가되지 않았다. 검사 보고·BMP는 배포 폴더 바깥에 보관했다.
4. 그 압축 해제본의 `--help`·`--quickjs-selftest`가 각각 종료0이다. 게임 데이터/언어/글꼴과 DLL은 압축 해제본을 사용했다.
5. 새 분리 사용자 저장소로 **메뉴 GUI2회 모두 종료0**이다. 첫 실행 기본0·두 선택·향상 선택/카운터7/7/7·저장1, 같은 저장소 재실행에서 향상1·8/8/8을 확인했다. 자동 인트로는 이 짧은 메뉴 검사에서 `intro=1`로 건너뛰었다. 실제 영상 경로는 제품1390의 별도 실행 결과를 따른다.
6. 원본/CD·기존 C++ fixture·AGENTS.md 보호**2,809파일**의 이름/내용은 작업 전후 같다. README.md 개요·기존 사용자 저장소를 변경하지 않았다. 원본 실행 파일은 실행하지 않았다.

초기 포장 실행기는 ZIP의 상위 폴더 이름을 빠뜨려 실행 경로를 찾지 못했다. 실제 `NetstormReborn-cpppj` 경로를 사용해 다시 확인했다. 압축 해제 영역 바깥에 둘 검사 산출물5개가 상위 검사 폴더에 있던 것도 정리하고 ZIP 전체를 재대조했다. 제품 파일이나 기대 해시를 바꿔 통과시키지 않았다.

CP-FR-1~4와 WB-FR-1~3은 완료다. WB E1503의 두 대응 행은 CP1390 최종 코드로 대조/갱신했고 대응표 검사9건도 통과했다. 전역 웹 기준선/오라클·웹 코드/번들은 올리지 않았으며 웹 향상 잠금은 유지한다. DN-FR은 문서 참조만 갱신했고 구현·실행/회귀는 재개하지 않았다.

이번 ZIP 확인은 메뉴 선택/저장/재실행과 정적/명령 실행 범위다. 자연 완주·실물 LAN·물리 주사율/다른 모니터·Windows11/ARM·음향 청취·탐색기 아이콘 표시는 사용자 확인으로 남긴다. 제품1390의439검사나 이전 전체 관문 결과를 새 ZIP의 전체 플레이 검증으로 확대하지 않는다.

## 재현과 원시

```powershell
cpppj/package-cpppj.ps1 -OutputPath extracted/cpp-frame-output-1391/NetstormReborn-11.01-cpppj.zip -NoBuild
python -X utf8 tools/verify_cpp_package.py extracted/cpp-frame-output-1391/NetstormReborn-11.01-cpppj.zip --extract extracted/cpp-frame-output-1391/unpacked-한글 --json extracted/cpp-frame-output-1391/package-verification.json
```

생성/검사/메뉴 로그는 Git 제외 `extracted/frame-output-package-1391*.log`, 실행/입력/보고·보호 해시·비교 산출물은 `extracted/cpp-frame-output-1391/`와 `extracted/frame-output-1390/package-*`에 있다. 저장소 원격 push는 수행하지 않았다.
