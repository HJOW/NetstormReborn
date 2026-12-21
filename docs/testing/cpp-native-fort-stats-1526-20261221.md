# 1526 — 부분 적재 중 복구 파일 게시 차단과 비영 Fort 통계

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **NB30의 통계0 현상을 실제 TCP에서 재현했고, 새 프로필에 대한 부분 적재 상실·재실행 검증은 수정 후 통과했다.** 정상 시작 대조는 호스트의 복구 파일만 확인했다. 상대 시작 완료와 기존 복구 파일의 읽기 부작용이 남아 **CP-MPBUG-4 전체 및 EL-10-06 선행은 미완료**다. 결과는 [JSON](cpp-native-fort-stats-1526-20261221-results.json)을 따른다.

## 재현

1524에서 만든 두 격리 Fort를 입력으로 삼았다. 기존 제품의 `WriteMemStream`·`WriteFortSp` API로 통계 두 WORD와 랭크 BYTE만 바꾼 시험 프로필을 만들었다. 호스트 입력은11·7·1, 상대는13·5·2다. 기존 통계 저장 알고리즘과 유효성 검사는 변경하지 않았다. 실제 게임이 처음 읽은 현재 Core도 이 값과 일치했다.

처음 제품에서는 서버 FortCount1/두 참가자·Begin0·자기 로그인14 구간에서 호스트를 종료했다. 디스크 Fort의 Core 앞10바이트는 보존됐지만, 같은 사용자 경로로 새 프로세스를 시작하면 양쪽 현재 Core가0이 됐다. 정상 종료만 두 번 한 별도 대조 프로필에서는11·7·1이 유지됐다. 최초 실패와 반복 재읽기 결과도 원시로 보존했다.

원문 `Netstorm.c`의 `004b54e0`은 post/known만 검사하고 저장한다. `004b6730`도 전투와10초 기한을 검사할 뿐 전체 적재 완료를 요구하지 않는다. `004b5890`은 복구 불가로0을 반환할 때도 Player/Core를 읽어 쓴다. 부분 적재 복구 파일의 미적재 참가자 Core가 다음 Fort 화면의 실제 Player 기록을 덮어쓸 수 있다. 원문과 순수 reader/writer 몸체·기존 fixture는 유지했다.

## 수정과 확인

실제 Native `RawCampaignSession::WriteReconnect`는 일반 전투의 로그인 타이머가 시작 후반을 마친 뒤에만 복구 파일을 게시한다. `reconnectCheckpointReady`는 Session마다 false로 시작하고, 기존 타이머의 일반 시작·사제 갱신 뒤 `saveReconnect` 경계에서 true가 된다. 메타·부분 적재의 저장은 FILE 열기 전에 유예한다. 기존 통신/저장 형식은 바꾸지 않는다.

첫 시도는 Begin DWORD가1인 동안만 허용했으나 정상 대조에서 실패했다. 원래 타이머가 Begin을 소비해0으로 지운 뒤 저장하기 때문이다. 이 조건은 폐기했고, 실제 완료 경계를 보존하는 최종 구현을 별도로 빌드·검증했다. 이 중간 실패를 통과로 바꾸지 않았다.

`raw_fort_core` 진단은 현재 Core/캐시의 살아 있는 앞10바이트를 16진 문자열로 읽기만 한다. 선택·적재·검증·저장은 실행하지 않는다.

최종 새 프로필 시험:

- 실제 메타 Ready 승인 뒤 소유 상대 PID만 일시 정지했다. 서버 프레임1480의 Fort1/2·Begin0·로그인14·server/boss1/1을 확인하고 호스트만 의도적으로 종료1했다.
- 상대 재개 뒤 정상 종료0, 같은 격리 경로의 두 새 게임 프로세스도 정상 종료0이다.
- 호스트 `0b000700010000040000`, 상대 `0d000500020000000200`은 파일 전후 및 재적재한 현재 Core에서 같다. 호스트 State만 바뀌고 상대의 모든 섹션은 같다. 손실 섹션은 없다.
- 이 시험에는 양쪽 `Saves/!state.dat`가 생성되지 않았다. 도구의 `nb30Verified:true`는 **이 새 프로필의 상실·재실행 경로**에 한정된다.

정상 시작 대조에서는 호스트 프레임1510의 FortCount2, 실제 현재 Core `0c000700010000040000`과 새976바이트 체크포인트의 자기 owner2 Core가 일치했다. Begin은 이미 소비돼0이었다. 반면 상대 체크포인트는4200프레임까지 관측하지 못했다. 양쪽 유한 실행은 종료0이지만 **정상 시작 대조 전체는 passed:false/exit1**이다. 파일 존재 조건이나 단언을 완화하지 않았다.

## 남은 작업

CP-MPBUG-4b는 다음 두 가지다. 첫째, 기존 불완전 복구 파일이 있는 사용자 경로에서도 복구 안내 조회가 현재 Fort 통계를 덮지 않도록 조사·수정한다. 기존 파일을 자동 삭제하거나 과거 프로필이 복구됐다고 표시하지 않는다. 둘째, 정상 대조 상대가 시작 완료/체크포인트에 도달하지 않은 원인을 조사하고 실제 양쪽 정상 시작·저장·재읽기를 마친다. CPP 전체 선행 완료와 다른 판본 이식 완료는 아직 아니다.

## 도구 사용법

게임 배포판에 포함하지 않는 콘솔 보조 실행 파일은 `netstorm_fort_stats_fixture.exe`다. 작업 루트·입력Fort·새 출력Fort·첫 통계·둘째 통계·랭크를 받는다. 출력은 명시 작업 루트의 `extracted/` 내부 새 파일만 허용한다. 기존 파일·범위 밖 경로·숫자 꼬리·랭크 폭을 거부한다. 두 Fort의 CoreData 외 모든 섹션 보존과 거부 경계4개를 합쳐6/6 확인했다.

```powershell
cpppj/build/bin/Release/netstorm_fort_stats_fixture.exe H:/Workspace/git/NetstormReborn extracted/cpp-native-early-host-1524/window/host/fort-before.fort extracted/my-fort-test/host.fort 11 7 1
python -X utf8 tools/cpp_native_early_host_probe.py --output extracted/my-new-loss-run --port 26980 --seed-forts extracted/cpp-native-early-host-1524/window
python -X utf8 tools/cpp_native_early_host_probe.py --output extracted/my-new-start-run --port 27180 --seed-forts extracted/cpp-native-early-host-1524/window --complete-battle
```

출력 폴더는 새 경로여야 한다. 실제 게임과 R은 각 출력 아래 별도 `NETSTORM_USER_DATA`를 사용한다. 프로세스 정지·재개·종료는 자신이 시작한 PID에만 적용한다. 사제 포획/희생·특정 적 공격·승리는 수행하지 않았다.

Release 게임·서버·보조/집중 대상 빌드 종료0, 메뉴180/180·복구 reader11/11·저장 관찰/정책18/18의 총209건 통과다. 전체 CTest는 재집계하지 않았으며1514의77실패사례/237실패체크는 계속 남는다.

보호2,817파일·실제 사용자 저장 폴더·이관했던 기존 ZIP6개는 해시 불변이다. 원시153항목은 Git 제외 로컬 `extracted/evidence/cpppj/cpp-native-fort-stats-1526-20261221-evidence.zip`(71,341,812바이트, SHA-256 `5131e882a2bc35f34f3a9f05cfb60a4808fe6546d24ffd521c72b51c34ac5978`)에 보관했다. 제품1526의 Netstorm.exe SHA-256은 `558e08d742b990cd9e65f500442dab7723317dd0371cace56b0a300fe96159a1`, R.exe는 `5879d6add17939b26244651b61f23596ffd057632fcd01191b63977ca73701e4`다. ZIP1525는 이전 제품이며 최종 CP-ZIP-1에서 다시 만든다.
