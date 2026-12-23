# E2947 LAN 재접속 `remote2` 재기동 재생 완료(EL-9-85) — 냉시작 재접속 제품 결함 4건 수정

2026-12-23, 작업 PC HJOW-Athlon. [E2946 중간 인계](elecpj-reconnect-replay-four-roles-2946-20261223.md)의 재개 순서를 이었다.

## 결과

| 구분 | 결과 |
|------|------|
| e2937 재생(이제 기본으로 재접속 연장까지) | 통과. 원격 앱 반납 → `remote2` 새 앱 → 시작 복구 질문 `Yes` → 저장 읽기 → 재접속 State7 → 로그인 → `host`·`peer`·`remote2`의 `reconnected` 관측까지 CPP와 같다 |
| `reconnected` 관측(세 역할) | 장기 전역 차이0, State·연결 Registry 차이0, GameAux 원시·배열·송신 물리·별도 소유자 차이0, `remote2` SP 원시 차이0 |
| 기본 재생 e2918·e2924·e2937(복구 IPC 연결 상태) | 3/3 통과 |
| 관련 단위 시험(재접속·복구·Fort 이름·네트워크 Client·편집 상태 등 12파일) | 144/144 |
| lint·`port-map`(228행 원천 일치)·`boundaries` | 통과 |

## 원인과 수정

E2946 문제 4(복구 읽기를 연결하면 `remote2` 첫 메뉴의 시각 조회가 1회 모자람)는 하네스가 `ClientLanRecovery`에 조회용 `inspectLegacy`·`inspectImage`를 주지 않아 시작 질문 조회가 거절(0)되고 질문 창이 뜨지 않은 것이었다. 제품과 같은 결선으로 바꾸자 그 뒤에서 **제품 결함 4건**이 차례로 드러났다. 모두 "저장 상태만 가진 새 프로세스가 메뉴의 복구 질문 `Yes`로 곧바로 LAN State7에 들어가는" 냉시작 재접속에서만 나타난다(실행 중 재접속은 앞 단계가 장치를 만들어 둬서 가려졌다).

| # | 증상 | 원인 | 수정 |
|---|------|------|------|
| 1 | `LAN State7의 현재 Fort 파일 장치 누락` | Fort 파일 장치(`editor.paths`)를 편집 checkpoint 설치 때만 만들었다 | `makeEditorFortPaths`로 분리하고, State7 앞단이 없으면 같은 Client 소유로 만든다(`#ensureColdFortDevices`) |
| 2 | `제품 일반 World의 현재 Fort 파일/변환표/장부/이름 고리 누락` | Fort 변환표·파일 이름 고리도 같은 이유로 없었다 | 같은 함수에서 `FortTypeConversionStorage`·`RawFileName`을 만든다 |
| 3 | 로그인 송신의 지역 Template 읽기 실패(`d\myonlinegame.fort`) | 복구 State7의 현재 Fort 선택이 설정 `newFort` 기본 이름을 골랐다. CPP `UberGump::SelectReconnectFortForState`는 저장 복구가 넣은 **pending 이름**(`SceneRemote`)을 고른다 | `NetstormNetworkClient.selectReconnectFort()`를 추가해 pending 이름(첫 NUL까지)을 현재 이름으로 고르고 일반 전투 로그인에 연결 |
| 4 | 로그인 패킷의 구독자 번호가 `0xFFFFFFFF`(CPP `0x00610003`) | CPP `BattleReconnectGlobals`의 `restoreOwner`·`restoreSubscriber`는 저장 읽기 **뒤** 다시 읽는 const 참조인데, elecpj는 읽기 전에 값을 복사해 넘겼다 | `netstorm-lan-reconnect.js`에서 두 값을 getter로 넘겨 읽기 뒤 값을 쓴다 |

### 시험 하네스

- `cpp-runtime-lan-support.mjs`: `recovery: true`면 제품 main의 `LanRecoveryHostService`와 `makeLanRecoveryHandler`를 preload와 같은 동기 응답 형식(`host.lanRecovery.request`)으로 빌려 준다. 렌더러는 제품처럼 `createRemoteLanRecovery`를 쓴다.
- `cpp-runtime-crt-start.test.mjs`: 모든 역할에 `recovery: true`. 재접속 자료의 연장 재생을 기본으로 올렸다(`NETSTORM_REPLAY_RECONNECT=0`이면 옛 세 앱 범위). 재접속 분기에서 GameAux·별도 소유자 집계 차이0과 `remote2` 관측을 단언하고, SP 원시 차이 기대표에 `remote2:0`을 더했다.
- `lan-battle-reconnect.test.mjs`: 저장 읽기 없이 재접속 표식만 세우는 두 시험에 실제 읽기가 넣는 pending Fort 이름을 채웠다(수정 3 뒤 빈 pending으로 실패했다).

## 남은 것

- EL-9-11: host·peer `reconnected`의 전체 객체 50BYTE·전투 seed·난수 소비·거주 구역 필드 대조. 이번 관측 범주(장기 전역·State·Registry·지형 목록/공간/TYPE·Deck 등)는 차이0이지만 50BYTE 전체 객체 비교는 관측 범주에 없다. **(정정, E2963: 전체 Session 덤프의 `pool` 행이 50BYTE 풀 원문 전체를 해시로 비교하고 있어 이미 차이0이었다. EL-9-11은 E2963에서 완료.)**
- EL-9-12~15·16(EV-8): 재접속 이후 끝 상태와 `UberReconnect.inc` 행 판정.
- ~~실제 Electron 창 두 대의 냉시작 재접속~~ → **E2951에서 확인(아래).**

## E2951 실제 두 창 확인 (2026-12-23)

`npm --prefix elecpj run build` 뒤 `NETSTORM_LAN_TEST_RESUME=1 NETSTORM_LAN_TEST_CONSTRUCTION=temple node elecpj/tools/smoke-lan-battle-start.mjs extracted/e2951-resume-temple`(개발 실행, 영어, 격리 사용자 루트).

| 단계 | 결과 |
| --- | --- |
| 대기실 → 전투(양쪽 phase14·Ready) → 호스트가 신전 건설 완료 | 통과 |
| 시험 소유 호스트 강제 종료 → 참가자 서버 인수(`LanHost`, 같은 World·사제·SP 6500) | 통과 |
| 호스트를 같은 사용자 루트로 재실행 → 시작 복구 질문 → `Yes` | 질문 표시, 재접속 phase14·Ready |
| 재접속한 호스트 | `LanClient`, owner1, **SP 1500**(신전 비용 반영), 사제 SID·좌표 복원, 서버 객체 행 일치 |
| 세 앱(Host·Peer·HostRestart) 오류·console 오류·외부 접속 | 0 |

DN 2.403(재접속한 쪽 SP 1500·거주 구역 정상)과 같은 장면의 elecpj 결과다.
