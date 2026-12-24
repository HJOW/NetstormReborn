# CPP 직접 멀티플레이어 서버 입력·로그인 — CP1561

**판정 보강(1563): 아래 전투14·PlayerKnown 관측은 로그인 단계 진입이다. 실제 시작 타이머 종료·저장 허용·활동 수신까지의 시작 완료 검사는 [1563](../testing/cpp-meta-login-race-1563-20261224.md)에서 보강했다.**
2026-12-24 HJOW-Athlon. 마지막 정밀 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. CP1560의 입력 계약을 실제 제품에 연결했다. **3차 목표 전체 완료가 아니다. R 원격 수락 정책, CM-DAIS-MP-1 희생·랭크/사망 안내 결선과 최종 회귀/배포가 남는다.**

## 사용법과 구현

Multiplayer에서 현재 Fort/이름을 고른 뒤 왼쪽 아래 Connect를 누른다. 세로 선택 목록의 `Connect to Multiplayer Server`에서 숫자 `IPv4[:port]`를 입력한다. 포트를 생략하면 현재 `rootServerBasePort`를 쓰고, 마지막 유효 주소는 사용자 Saves/options.cfg의 `multiplayerServerAddress`에 정규화하여 저장한다. 새 프로필에는 지정된 원격 기본 서버가 없다. 취소하면 연결 선택으로, 그 선택의 Cancel과 다음 Multiplayer Options의 Cancel을 누르면 메인 메뉴로 돌아간다.

`Find Multiplayer Server`는 기존 UDP 검색/필요 시 로컬 서버 실행을 선택한다. Host/Join Local Battle과 그 Server Address는 별도의 LAN 대기실 기능이며 유지했다. 새 선택 목록은 원본 HTML `$Menu`의 세로 행을 사용해 좁은 화면에서 버튼이 가로로 넘치지 않게 했다. 여섯 언어 번역을 공통 xlat에, 유럽 세 언어는 재생성 override에도 넣었다.

직접 접속은 입력 모달 안에서 월드를 교체하지 않는다. 공통 입력 큐의 Connect,8 → 실제 State19(Fort/Core/CS 준비) → 36(주소/포트) → 26/27(TCP/로그인) → 기존 메타 33 순서다. 해당 전송만 공인 유니캐스트 IPv4를 허용하며 전투에 같은 전송을 인계한다. 기본 LAN 전송은 그대로다. 목적지 이름을 자동 조회하거나 폐기 공식 서버를 사용하지 않는다. 네트워크/저장/fort 패킷 형식 변경은 없다.

주소 오류는 입력창을 유지한 채 번역한 안내를 표시하며 잘못된 값은 저장하지 않는다. TCP 실패/서버 무응답은 기존 38의 자동 로컬 서버 전환 대신 20 → 3으로 복귀하고 메인 메뉴에 실패 안내를 띄운다. 로그인 기한은 요청마다 실제 벽시계 15초이며 명시 응답을 받은 뒤 사람의 안내창 확인에는 적용하지 않는다.

## 검증

Release NetstormCpp/NetstormRoot 및 집중 대상 빌드 종료0. 입력4·일반 전송34·메타 master 상실3·공통 입력창13, 합계54사례·실패0이다. 전체 CTest를 새로 실행한 결과는 아니다.

`tools/cpp_direct_server_probe.py`는 실제 제품/서버를 새 Git 제외 자료 폴더에서 실행한다. 게임 ACK·월드·승패를 주입하지 않는다. 처음 Connect는 화면의 Native 버튼, 이후 선택은 실제 메뉴/입력창을 사용한다. 모든 자식은 `NETSTORM_USER_DATA`를 출력 폴더 아래로 격리하고 자기 자식만 정리한다. 포트 충돌은 다른 묶음으로 최대3회 재시도하며 타 세션 서버를 종료하지 않는다.

| 사례 | 근거 폴더(`extracted/evidence/cpppj/` 아래) | 결과 |
| --- | --- | --- |
| R.exe 직접 접속, 설정 기본값과 다른 포트 | direct-server-1561-final-root (25780) | 실제 양쪽 메타/준비/전투14·PlayerKnown, Client 두 개 종료0 |
| elecpj 단독 Node 서버 직접 접속 | direct-server-1561-node (24780) | 실제 양쪽 메타/준비/전투, Client 두 개·Node 종료0 |
| 기존 UDP 검색 | direct-server-1561-udp (25380) | 새 메뉴의 검색 선택으로 양쪽 메타/전투·Client 종료0 |
| 잘못된 포트70000, 수정/취소 | direct-server-1561-final-invalid | 오류 표시·입력창 유지·취소·메인 메뉴 복귀·종료0 |
| 연결 거부(서버 없음) | direct-server-1561-refused (25180) | 실패 안내·메인 메뉴 복귀·종료0, 로컬 서버 자동 실행 없음 |
| 연결은 받지만 로그인 응답 없음 | direct-server-1561-final-timeout (25580) | 실제 27 대기 → 기한 뒤20/3 → 실패 안내/메인·종료0 |
| 저장값 재시작 | direct-server-1561-restart | Node 시험의 격리 사용자 자료 사본을 새 프로세스로 읽어 `127.0.0.1:24780` 초기 표시·취소/메인·종료0 |

각 probe의 result.json은 `passed=true`, 원본 두 폴더·기존 fixture·AGENTS 경로/해시 불변이다. 설정 저장 파일에서 양쪽 `multiplayerServerAddress = "127.0.0.1:24380"`도 직접 확인했다. 저장값 재시작은 새 옵션 값을 주입하지 않고 기존 옵션 사본을 읽었으며, 저장 전투 자동 재연결 질문만 `startupStateCheck=0`으로 끄고 주소 초기 표시를 캡처했다.

초기 검사 도구는 Native Connect를 문자열로 찾았으나 일반 보고의 클릭 대상에 없어서 실패했다. 실제 Native 버튼 좌표로 교정했다. 처음 여섯 HTML Button을 가로로 놓은 화면에서 Cancel이 화면 밖으로 나가는 것을 발견해 기존 `$Menu` 세로 목록으로 고쳤다. 오류/수정 전 원시도 삭제하지 않았다. 최종 무응답 제한 교정 뒤 R과 오류/무응답을 다시 실행했다.

최종 Netstorm.exe SHA256 `10a60082951fd685a0062498e86655449aa133b259a182efe8b717cabac493a9`, R.exe `1b51153e2578128d478ccacfcafca25cb6f60432bbffdab825319c1fc1550426`. 최신 ZIP은1557 그대로이며 이번 개발 빌드를 배포 마감으로 세지 않는다. Node/UDP 관측 뒤 바뀐 제품 코드는 직접 로그인 기한의 요청별 재설정/응답 시 해제뿐이며, 최종 R·잘못된 입력·무응답·설정 재시작은 이 최종 빌드를 사용했다. 과거 probe에 실행 전 바이너리 해시 필드가 없던 한계는 유지하고 이후 도구는 이 필드를 기록한다.

## 남은 3차와 이식 인계

CP-MPIP-2의 UI·두 서버 호환·실패/기한·UDP 관문은 통과했다. R.exe의 기본 소켓 수락/로그인 subnet 관문은 이전 LAN 한정이라 공인 원격 참가자용 정책을 더 구현/검증해야 한다. 이번 실제 주소는 모두 loopback이며 실물 WAN/P2P 라우터 연결 확인을 뜻하지 않는다. CP-MPIP-3의 외부 접속 기록/이 사용법은 작성했고 최종 정책/회귀/배포 때 갱신한다.

CM-DAIS-MP-1 조사: 기존 디컴파일 `originals/Netstorm.c`의00449b30은 상태 값에00448fd0(현행 BattleGate.TeamFinished)을 넘긴다. noIsland 보상의00448260 → 0044fa00은 랭크 상한/현재 Core 갱신·채팅 접두·내용물 삭제·기초 기술 선택·NewRank·snapshot·로컬 저장 전체다. `RawCampaignRitual.inc`에는 이 두 훅 외에 로컬/다른 사제 사망 Tell도 미연결이다. **아직 수정하지 않았다.** 단순0 또는 rank++로 대체하면 안 된다. 분석에는 기존 동일 호스트 디컴파일 자료를 재사용했고 REA binary_session은 열린 타깃 없음만 확인했다. 새 REA 함수 분석/원본 실행 증거는 없다.

다른 판본 문서는 사용자 지시대로 수정하지 않았다. 목표 종료 시 DN/EL에 같은 옵션 키·진입/실패/시간 계약과 필요한 공통 번역 배포 반영을 전달한다. webpj는 멀티플레이를 추가하지 않는다.
