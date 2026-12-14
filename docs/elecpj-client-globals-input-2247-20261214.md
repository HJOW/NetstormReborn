# E2247 — 같은 실제 LAN 실행의 Session·장기 전역 입력 보존

HJOW-Athlon에서 E2246 관측 실행본의 세 창을 격리 실행했다. 원래 메뉴의 이름 입력, Host/Join, 실제 세 명 명단, Start, Ready, 자연 대기와 정상 종료를 수행했다. 전투 결과나 유닛 상태를 주입하지 않았다. NETSTORM_USER_DATA는 새 extracted 하위 역할별 UserData다.

## 같은 요청과 실제 입력

capture-cpp-lan-scene.py에 선택 사항 --client-globals를 추가했다. 선택 시 netstorm_session_with_globals 한 요청의 응답을 Session과 Client 전역으로 분리한다. 별도 전역 요청은 하지 않는다. 기존 수집의 기본 동작은 유지한다.

패커는 원래 mcp.json의 실제 도구 요청이 역할마다 정확히2개인지 확인하고, 각 응답 문자열이 Session 원문 + 전역 원문과 바이트 단위로 같은지 검증한다. manifest에는 원래 MCP 파일 SHA-256, 요청ID, 결합 응답 SHA-256, 파일별 압축/원문 해시를 보존한다. reader는 선언·파일 존재·결합 응답 해시와 E2246의 고정 스키마를 검증한다. 옛 실행의 clientGlobals는 null이며 새 값을 합성하지 않는다.

독립 fixture: elecpj/tests/fixtures/cpp-lan-socket-input-e2247. 본문50파일, 1,760,210바이트에 manifest가 추가된다. .gitattributes의 -text로 원문 해시를 유지한다. 실제 시작 cfg/환경/CLI, 패킷, 시각, 프레임, 소켓 IO, CRT clock, State 초기화 전28BYTE 할당, 저장 Fort/976BYTE checkpoint와 두 관측을 같은 실행에 묶었다. C++ SP 최초 할당36BYTE×32의 초기 원문은 이 관측에 없으므로 그것까지 기록했다고 주장하지 않는다.

## 실물 결과

- 실행본 SHA-256: d29360484d1d68bbbe99bba460b19bb147de30fe6afabf163f76f0dbfd66b3af.
- TCP/UDP 포트: 51642~51645.
- 자연 대기: 6.545330599998124초.
- Host/Peer/Remote 종료 코드 모두0. 부팅 전 후보 설정 원본의 종료 후 불변 모두 true.

| 역할 | 시작/안정화 프레임 | 소켓 IO행 | CRT호출 | State 할당 | SP offset 시작→안정화 |
| --- | --- | --- | --- | --- | --- |
| Host | 1600/2140 | 4604 | 33 | 1 | 30→39 |
| Peer | 865/1449 | 3054 | 77 | 1 | 110→119 |
| Remote | 209/802 | 1635 | 50 | 1 | 47→56 |

세 역할의 지형99캐시는 모두 생성돼 있었고 두 관측 사이 같은99값을 유지했다. Client 사이 캐시는 서로 달랐다. 각 분류 캐시는 initialized0/TYPE102/255BYTE0을 유지했다. SP 순열은 항등32값이며 물리288DWORD는 모두 두 관측 사이 바뀌었다. SP 추적 offset은 각 실제 offset과 같았다. 이 값들은 실제 관측의 판정이며 JS와 일치한다는 판정은 다음 단위다.

## 검증

- Node26 관련16/16, 3,847.217ms.
- Node22 관련16/16, 3,661.3132ms.
- 새6관측의 폭·안정 캐시·변화 SP, 같은 실행 IO/CRT/State·원본 불변을 확인했다.
- 선언 누락, 다른 역할 응답 결합, 압축 파일 해시 손상을 임시 복사본에서 거부했다.
- Python 두 도구 py_compile, Electron lint, 대응표228행, 공유 경계56파일/직접 throw28곳·15파일 통과.
- Electron 정기 전체3,457/3,457, 443,819.1906ms. 실패/취소/skip/todo0.
- 종료 후 네 실제 포트의 TCP/UDP 재바인드 통과.

다음은 이 입력을 실제 JS Runtime으로 재생해 같은 여섯 지점의 Session과 장기 지형/SP를 비교하는 b9c3다. 나머지 GAME_AUX·다른 시작 상태도 남는다.
