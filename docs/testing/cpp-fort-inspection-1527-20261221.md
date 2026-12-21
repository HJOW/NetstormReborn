# 1527 — 복구 안내 조회의 현재 Fort 통계 보존

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **1526에서 현재 통계가0으로 보였던 기존 두 프로필을 같은 복구 파일을 보존한 사본으로 다시 열었고, 양쪽 통계 보존을 확인했다.** 복구 안내 조회와 실제 재접속 반영을 구별했다. CP-MPBUG-4b의 기존 파일 문제는 완료이며, 상대 정상 시작/체크포인트가 미관측인 CP-MPBUG-4c는 계속 남는다. [결과 JSON](cpp-fort-inspection-1527-20261221-results.json)

## 변경

원문 `004b5ba0`의 startupStateCheck는 `004b5890`으로 읽고 저장시각/참가자 조건에 따라 안내를 표시한다. 이 읽기는 안내를 표시하지 않을 때도 실제 Player/Core를 덮어쓴다. 원문의 `004b8cb0` 재접속 부모와 현재 `UberReconnect.inc`는 실제 StateReconnect 실행 때 같은 파일을 다시 읽는다. 따라서 안내 단계에서 재접속 자료를 현재 게임에 미리 반영할 필요가 없다. 원문은 재디컴파일하거나 변경하지 않았다.

`SavedStateReadPurpose::Inspect`는 같은 원문 `ReadSavedState`의 출력을 독립 Player9·이전 이름·복구 번호·꼬리 전역에 보관하고 signed 저장시각 반환만 사용한다. 실제 현재 Fort·Player·메타데이터·Core 포인터/캐시·복구 전역은 빌리지 않는다. 파일 존재/원문 부분 읽기와 이미지 구조 검사는 그대로다. 디스크/VFS의 파일명 고리는 원래 I/O 순서대로 소비한다.

`ClientLanRecovery::InspectSaved`도 기존 저장 자료/메타데이터/현재 정책 검증을 통과한 뒤 이 조회 목적을 전달한다. 손상 자료를 Legacy로 우회하지 않는다. `EditorStartupStateHooks`의 안내는 Inspect를 사용한다. 실제 StateReconnect는 기존 기본값 Apply로 파일을 다시 검증하고 원래 전체 Player/메타데이터/복구 번호를 반영한다. 기존 원문 reader와 저장/통신 형식은 바꾸지 않았다.

## 검증

- 복구 집중13/13, 메뉴180/180, 총193건·실패체크0·종료0. 최종 Release 게임/서버/집중 빌드도 종료0이다.
- 새 검사는 이미지/Legacy 디스크와 정상/참가자 부족/종료 표식을 교차한다. Inspect의 현재 통계/캐시/Player/메타데이터/SP/난수/복구 전역 보존 뒤 Apply의 기존 전체 출력까지 확인한다.
- broker의 Legacy/Ordinary/LanEmpty 조회 뒤 실제 반영과, 손상 자료의 조회 거절도 검사했다. 기존 Apply의 signed 시각·반환0 뒤 부분 효과 기대는 유지했다.
- 실제 게임2회는 `extracted/cpp-native-fort-stats-1526/nonzero/{host,bot}/user`를 각각 새 사용자 경로로 복사했다. 이전에0으로 보였던 입력이며, 복구 파일이 없는 프로필로 대신하지 않았다.
- 호스트 현재 Core `0b000700010000040000`, 상대 `0d000500020000000200`은 디스크의 앞10바이트와 일치했다. 두 게임 모두 정상 종료0이다. 기존 `!state.dat`와 관련 자료의 해시, 입력 프로필 전체 해시도 그대로다.

```powershell
python -X utf8 tools/cpp_fort_inspection_smoke.py --source extracted/cpp-native-fort-stats-1526/nonzero --output extracted/my-new-fort-inspection
```

입력은 host/user·bot/user가 있는 기존 격리 실행이며, 출력은 extracted 내부의 새 폴더여야 한다. 도구는 새 게임/프로필 사본만 실행하고, 실제 현재 Core와 디스크 및 기존 복구 파일을 대조한다. 각 게임의 NETSTORM_USER_DATA는 출력 아래다. 입력 프로필과 원본 게임은 수정하지 않는다.

보호2,817파일·실제 사용자 폴더(파일0, 빈 Server/logs)·이관 ZIP6개·1526 근거 ZIP은 해시 불변이다. 원시21항목은 Git 제외 로컬 `extracted/evidence/cpppj/cpp-fort-inspection-1527-20261221-evidence.zip`(2,998,842바이트, SHA-256 `21bf11119d8f3c9bca09a6c5cc3fc39390b4ace5f209bac08161f0bde7a335f5`)에 보존했다. Git에는 코드와 텍스트 근거만 반영한다.

제품1527 Netstorm.exe SHA-256 `141d52b532d9d78793437ac6bccf449d7fcb4f65237f7b2dfd2a0b581b552b89`, R.exe `8a4f8c4957bac1c50f4cdfb9b52c70c6dd9adff3ee3d07b4265a3ac7f9992dbc`다. 전체 CTest는 재집계하지 않아1514의77실패사례/237실패체크가 남는다. 1526 정상 시작 대조의 상대 타이머 완료·체크포인트 미관측을 다음으로 조사하며, NB30 전체/EL-10-06 선행을 완료로 바꾸지 않는다. 포획/희생·특정 적 공격·승리는 수행하지 않았다.
