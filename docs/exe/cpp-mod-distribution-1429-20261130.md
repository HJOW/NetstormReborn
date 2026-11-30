# cpppj MOD 배포 관문1429

2026-11-30, 작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 원문 재디컴파일·변경과 새 C++ 빌드는 없다. 제품1428/11.01의 검증된 실행 파일을 재사용하고 CP-MOD-5c를 마쳤다. CP-MOD-1~5 전체 구현·검증 완료와 자연 완주·실물 LAN 사용자 확인은 구별한다.

## 배포 구성

[package-cpppj.ps1](../../cpppj/package-cpppj.ps1)은 실행 파일 옆 `modding/v0/`에 실제 API·고정 수학·패키지 검증기·고정 Acorn을 넣는다. 수학 번들의 상류172개 패키지 고지 전체·색인·출처, Acorn8.19.0 MIT 본문/출처, 기존 QuickJS-ng 고지, 공통 v0/LAN-v1 계약·CPP 대응표를 포함한다. 사용자 Saved Games/Mods는 수집하지 않는다.

`examples/modding/`에 공통 `session-observer.nsmod.json`·`tcp-probe.nsmod.json`과 한국어/영어 기본 설치 안내를 넣었다. 기본 꺼짐·Enable 후 다음 미션 적용·현재 전투 고정 원문/로컬 오류·LAN 일치 제약·사용자 경로·INFO 로그 정책을 안내한다. 제작자용 전체 한국어/영어 문서는 사용자 지시 순서대로 CP-POST-MOD-1 다음에 별도로 작성한다.

ZIP 검증은 모든 계획 항목의 이름/크기와 압축 해제 스트림 SHA256을 원천 파일 또는 생성 텍스트와 대조한다. 중복 이름·MOD 필수 경로 누락·사용자 설치 모드/상태·로그·PHP 잔재를 거부한다. 매개변수 생략 시 입력받고 빈 입력이면 정상 취소하는 기존 사용법을 유지했다.

## 실제 관문과 범위

첫 ZIP은2,133항목/238.8MiB 비압축이며 한글 경로에 풀었다. 모든 실행은 이 사본의 최상위 Netstorm.exe와 `game`을 사용한다. 모드 런타임은 EXE 옆 자료에서 적재하며 개발 fallback을 사용할 수 없는 경로다. Windows 사용자 데이터는 검사별 별도 루트다.

| 검사 | 실제 결과 |
| --- | --- |
| MOD 꺼짐 TCP | 새 두 참가자/로그인14·월드8,299·SP/포트·VM0, 두 종료0 |
| 동봉 관찰 예제 | WB/Acorn 정적 검증→실제 Store 파일 적재→Tutorial2 진입/브리핑 입력·3.246게임초 대기, guest 생성/등록/시작 각1·활성1·종료0 |
| 관리 비활성/삭제·기존 ID 복구 | 실제 Escape/Options/Manage Mods 입력, 설치 빈 값·현재/복구의 최초 원문/seed 유지, 공유6,147/로컬 파생48·SP8슬롯6,500 일치·세 종료0 |
| 로컬 오류·다음 활성·기존 ID 복구 | owner2 공개 tick30의 의도적 오류, 실제 재활성 후 옛 오류 중지 유지, 복구 guest0·host1·공유7,317/로컬44·SP 일치·세 종료0 |
| CLI | 도움말0, QuickJS 자체 검사0, 배포 경로 빈 입력 취소0 |
| 창 없는 검사 | CPP 공통 대응표3/3, Python 패킷/실행 증거20/20, 변경 Python AST·PowerShell 구문 검사 |

최종 성공 게임은9프로세스 모두 종료0이다. TCP 예제는 검사 도구가 WB 정규화 원문을 별도 사용자 Store 파일에 준비하고 제품이 이를 다시 검증한다. 이 단계가 파일 선택기를 통과했다고 확대하지 않는다. 실제 관리 UI 삭제/활성 입력은 위 두 복구 사례에서 실행했다. OS 파일 선택기를 포함한 가져오기/교체의 기존17회 관문은 [1410](cpp-modding-management-1410-20261130.md)의 범위다.

최초 검사 실패도 보존했다. `observer1`은 적재 전 정상 null snapshot을 검사기가 읽어 종료0 뒤 실패했고, `observer2`는 정상 INFO를 디스크 파일에 요구해 실패했다. [ErrorLog.cpp](../../cpppj/src/platform/ErrorLog.cpp)의 RecordLine은 INFO를 메모리에 보관하다 경고 이상에서 파일을 열어 최근 활동을 쓴다. 이 정책에 맞춰 `observer3`은 실제 guest 계수와 두 시각 표본 사이의 진행을 확인했다. INFO 파일이 없음을 오류로 숨기지 않는다. 첫 CLI는 잘못 쓴 `--quickjs-self-test`로2였고 올바른 `--quickjs-selftest`만0으로 기록한다.

## 최종 ZIP·보호

정확한 최종 ZIP 경로·바이트 수·SHA256과 실제 사례 값은 [기계 감사](../../cpppj/mod-distribution-1429.json)에 있다. 실행 EXE SHA256은 `f23741a0202aa3e2a8a7670a407cc5285d74b8a48697a06f363759dafcea035a`다.

실제 실행 후 안내 문구와 CPP 완료 상태를 반영해 최종 ZIP을 다시 만들었다. 실제 실행한 압축 해제본과 달라진 것은 `BUILD_INFO.txt`·`examples/modding/README.txt`·`modding/v0/cpp-bindings.json` 세 비실행 항목뿐이며 나머지2,130개 파일은 SHA256이 같다. 최종 ZIP은 전체 검증을 다시 통과했다. 이 변경 뒤 실제 게임을 반복 실행했다고 세지 않는다.

압축 해제 설치2,133파일·보호 기준3,232파일·이전 실행 자료1,393파일은 실제 실행 전후 해시가 같다. 원본/CD·AGENTS·루트 README 개요를 바꾸지 않았다. 공유 계약의 변경은 CPP 대응표의 배포 완료 상태뿐이다. 새 보조 EXE와 외부 연결은 추가하지 않았다.

## 재현 도구

```powershell
./cpppj/package-cpppj.ps1 -OutputPath <새 ZIP 경로> -NoBuild
python -X utf8 tools/cpp_mod_package_smoke.py --package <압축 해제 최상위> --output <새 결과 경로>
python -X utf8 tools/cpp_lan_opponent.py --exe <압축 해제 Netstorm.exe> --game <동봉 game> --output <새 결과 경로> --steady-seconds 3
python -X utf8 tools/cpp_mod_frozen_recovery.py --exe <압축 해제 Netstorm.exe> --game <동봉 game> --output <새 결과 경로> --case all
```

새 관찰 도구는 동봉 예제만 읽고 단일 미션 진입·브리핑·대기를 수행한다. `Peer`의 선택 인자 `mission`은 동일 제품 CLI의 `--mission`만 추가하며 기존 LAN 호출 동작을 바꾸지 않는다. 관문 자료는 `extracted/cpp-mod-package-1429/`에 있다. 포트는 이번 LAN18800/18799/18801, 관찰19799를 사용했다. 실제 실행은 AGENTS의 호스트 예외/사용자 허용 범위에서만 수행한다.

CP-MOD-5 전체가 끝났으므로 다음은 **CP-POST-MOD-1 DN 계획 동기화 → CP-POST-MOD-2 한국어/영어 제작 안내**다. DN 구현의 일시 중지는 유지한다. 원본 전체 동일성·자연 완주·물리 입력/실물 LAN·다른 OS/ARM의 사용자 확인은 이 관문으로 완료 처리하지 않는다.
