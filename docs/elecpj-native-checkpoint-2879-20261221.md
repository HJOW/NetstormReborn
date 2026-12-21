# 실제 두 창의 Native 시작·활동·통계 보존(E2879)

**EL-CP1528-1을 같은 Windows PC의 직접 LAN 대기실 조건에서 완료했다.** 새 실행폴더의 두 창에서 실제 Ready/Begin과 타이머 후반·상호64h 수신·현재/체크포인트/디스크/재실행 Core 일치를 확인했다. Fort1/2 중 호스트 상실(EL-CP1526-1), 다른 두 PC의 메타 시작, 정상 전체 재접속 완료는 별도 미완료다. 따라서 EL-10-06 전체를 완료 처리하지 않는다.

## 결과

CPP1526이 실제 writer로 만든 `extracted/cpp-native-fort-stats-1526/nonzero/{host,bot}/user`를 각각 새 사용자 폴더에 복사했다. Nativehost·Nativebot의 서로 다른 비영 Core는 시작 전 `0b000700010000040000`·`0d000500020000000200`이다. 입력 파일/상위 경로의 링크를 거부하고 각 원본 파일 해시를 보존했다.

| 관측 | Host | Peer |
| --- | --- | --- |
| 실제 배틀 owner | 1 | 2 |
| 시작 뒤 Core | `0c000700010000040000` | `0e000500020000000200` |
| 타이머·Begin | loginEnd0·소비0 | loginEnd0·소비0 |
| 실제 수신 기록64h | 1회 이상 | 1회 이상 |
| 확정 복구 거래 | LanEmpty·976BYTE·tail0 | LanEmpty·976BYTE·tail0 |
| 현재=체크포인트=디스크=재실행 | 일치 | 일치 |
| 재실행 실제 Inspect | 반환0·Core 불변 | 반환981689·질문·Core 불변 |

호스트의 마지막 디스크 체크포인트는 상대 정상 종료를 반영해 상대 flags0x102·참가자1이므로 질문을 생략했다. Peer는 참가자2가 남아 실제 질문을 표시했다. 두 경우 모두 실제 Inspect만 실행됐고 Apply는 호출되지 않았다. 질문을 지우거나 복구 Yes를 선택하지 않고 원래 종료로 반납했다. **실제 게임4회 모두 OS 정상 종료0**, 각 실행의 page/console 오류·경고·외부 HTTP0이다. 실제 게임 시각을 사용했고 고정 프레임·연결/Ready/완료/통계 값은 대입하지 않았다. 공격·포획/희생·승리와 편집기 배치는 하지 않았다.

두 창이 완전히 겹치면 Chromium이 뒤 창을 hidden으로 판정해 원래 게임의 visibility 정지가 동작했다. 검사 장치는 자기 ChildProcess의 PID·시작 시각·실행 경로를 재검증한 뒤 **OS 창 위치만** Host(0,0)·Peer(800,0)으로 옮긴다. 크기/쌓임 순서·게임 설정은 보존한다. 입력/타이머를 우회하거나 document.hidden/일시정지 값을 덮지 않았다. 같은 두 창의 실제 렌더러가 hidden false로 진행한 것을 기록했다.

## 실행 형태와 근거

제품 변경은 E2873까지이며 이번 변경은 검사 도구뿐이다. E2878 소스 `931c8c41b` 뒤 `node elecpj/tools/package.mjs --platform win32 --arch x64 --out extracted/native-checkpoint-2879-package`로 새 폴더를 만들었다. `build-ovcS3f/Netstorm-win32-x64`,2,253파일, Netstorm.exe SHA-256 `9c3f651dd0d5d4de21583b8a9fcc3e75e0936b6f9b4a2efbf8e4c106649ecf39`다. main/preload/dist58파일이 현재 소스/빌드와 바이트 일치했다. 새 ZIP을 생성한 결과는 아니며 최종 ZIP 확인 EL-11-09는 남는다.

최종 실행은 `extracted/native-checkpoint-2879-runtime-r7/report.json`이며 두 전투/재읽기 화면도 같은 폴더에 있다. [집계](elecpj-native-checkpoint-2879-20261221.json)에 관측과 해시를 기록했다. 중간 시도 r1~r6도 삭제하지 않았다: r1 고정 프레임 전용 클릭 보조기, r2~r4 완전 가림 정지, r5 Electron에 없는 Browser.getWindowForTarget/실패 관찰기의 준비 전 조회, r6 질문 강제 기대다. r6의 실제 두 시작/저장은 통과했지만 전체 실행은 실패로 유지한다. 일곱 시도의 입력 프로필 장부 모두 최종 원본과 동일했다.

## 사용법

```powershell
node elecpj/tools/smoke-native-checkpoint.mjs <배포폴더> <새결과폴더> <host·bot프로필부모>
```

Windows의 실제 창 검사다. 프로필은 부모 아래 `host/user/CustomMaps/D/Nativehost.fort`·`bot/user/CustomMaps/D/Nativebot.fort`와 각 설정/저장 자료를 가진다. 원본 밖의 새 출력 경로만 허용하며 원본/이전 결과를 덮지 않는다. NETSTORM_USER_DATA·Chromium 프로필과 로컬 서버 존재 자료도 해당 출력으로 격리한다. 실제 창 실행 확인 규칙과 전체 회귀/빌드와의 순차 실행 규칙을 적용한다. 위치 helper는 렌더러 API가 아니고 Node 검사 장치에서 소유 ChildProcess만 받는다.

전체 Electron lint·host-plan/feature-boundaries3/3도 통과했다. 공유/제품 소스·번들은 불변이며 Electron 과거 LAN CRT15실패는 미해결이다. 차수는 Electron6/3·Node26 2/4·Node22 5/8을 유지한다. 다음은 실제 부분 적재 중 호스트 상실의 통계/파일 보존이다.
