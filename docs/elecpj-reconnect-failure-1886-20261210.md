# E1886 — 재접속 거절의 공통 큐와 실제 메뉴 안내

2026-12-10 착수·2026-12-11 마감, HJOW-Athlon. 작업 단위 `EL-9e3c1c`, 선행 HEAD `be943f7a4`(E1885). 사용자 중지 요청에 따라 이 단위의 검증·문서·커밋 뒤 목표를 일시 중지한다. 원본/CD·기존 fixture는 수정하지 않았다.

## 구현과 CPP 근거

CPP `UberReconnect.inc:21`처럼 읽기 거절의 catch는 current 전체를 복원하고 next[0]을0으로 만든 뒤 같은 호스트 `ClientState`에 `ModRecoveryFailed`를 게시한다. 그 뒤 실제 `TakeFailure`를 한 번 소비한다. 기존 다른 전환이 있으면 `Post`가 보존하며, 별도 안내 큐를 만들지 않는다. 반환하는 `{rejected,failure}` 진단 계약도 유지한다.

CPP `UberGump.cpp:2054`에 따라 부팅/설치 읽기에서 남은 실제 실패도 Native Poll 뒤에 관찰한다. 호스트 큐가 비어 있고 그 Tick에 다른 호스트 전환을 소비하지 않았을 때만 게시한다. 새 안내는 다음 Tick의 `takeAfterPoll`에서 소비되며, 공유 웹 프레임이 같은 안내를 미션 요청으로 잘못 소비하지 않도록 실제 처리 여부를 반환한다. World callback 대여 중에는 소비를 미룬다.

실행은 CPP `UberGump::Execute`(`:2178`)의 MainMenu→Html 안내 순서를 따른다. 같은 제품 Editor/LAN owner가 자기 World·UI·방을 기존 정리 경로로 반납하고 Guide를 닫는다. 메뉴 표시를 선택한 뒤 고정 `MOD LAN` 제목·6개 언어 복구 본문·Back→Tell Blank 단추를 실제 TellWindow에 표시하고 공통 호스트 phase를 Dialog로 바꾼다. Native State3이나 새 성공 상태를 합성하지 않는다. 세부 실패 문자열은 화면에 노출하지 않고 기존 복구 진단에 남긴다.

E1872의 시작 질문 `checkRecoveryStartupState`는 reader/질문만 담당하도록 바꿨다. 거절 안내를 설치 도중 즉시 열지 않고 제품 공통 Poll의 같은 큐로 보낸다. 명시 독립 호출자용 `postRecoveryFailureTell` 어댑터는 유지하지만 제품 부팅·설치·재접속은 호출하지 않는다.

## 검증

게임 창 없이 실제 제품 앱·Native 저장소·World·메뉴/폰트·TellWindow와 시험 전용 사용자 파일을 사용했다.

| 검사 | 결과 |
| --- | --- |
| 저장 부재/다른 전환 보존·실제 안내 집중 | 2/2, 3,673.6087ms |
| 실제 Fort 설치의 차단 저장 읽기 | 1/1, 5,025.8732ms |
| 제품 네트워크/복구 owner 3파일 | 49/49, 17,538.0215ms |
| 재접속/시작 UI/편집 State/플랫폼 연관 6파일 | 54/54, 229,954.6818ms |
| 실제 Dialog 단계·Back 단추 집중 | 1/1, 3,656.7584ms |
| Electron 전체 lint | 통과 |
| 대응표/공유 경계 CLI | 통과,226행·56경계 파일·직접 throw28곳/14파일 |
| Electron 제품/host build | 통과, 제품7,022,745바이트 |
| Electron 정기 전체(Node26 v26.13.0) | 3,120/3,120, 559,717.7633ms |
| 웹 Node26 정기 전체(v26.13.0) | 7,207/7,207, 955,961.2048ms |

저장 부재 검사에서 current 전체/next[0] 복원과 게시 직후 실패 소비를 확인했다. 다음 Poll에서 실제 안내가 생기고 이후 Poll에서는 같은 창이 유지된다. 다른 `Tell`이 대기 중이면 실패를 앞서 소비하지 않고, 그 전환이 끝난 다음 Native Poll에 게시하고 그 다음 Tick에만 표시한다. 실제 Fort 설치 검사에서는 손상된 `.lan` 기록을 reader가 거절하고 설치 프레임에 게시한 뒤 다음 Tick에 World가 반납되고 같은 메뉴 안내로 복귀한다.

조사/검사 로그는 `extracted/elecpj-reconnect-tell-*-1886.log`에 있으며 Git 제외다. 정기 전체 회귀는 Electron 뒤 웹 Node26 순서로 실행했고 모두 통과했다. 웹 번들 동일성 검사도 전체 회귀에 포함된다. 다음 정기 차수는 Electron E1889·웹 Node26 E1890·Node22 E1891이다.

## 후속

다음 구현은 `EL-9e3c1d` 세션 복구 lease 반납이다. 출하 IPC/복구 장치(e), 캡처(f), 입력(g), 연결 감시(h), 두 Client 전체 복원(i), 실제 두 창(c2)은 남는다. `UberReconnect.inc` 대응표는 partial을 유지한다.

사용자 요청으로 이 단위 문서·로컬 커밋 뒤 목표를 일시 중지한다. 다음 단위는 착수하지 않았다.
