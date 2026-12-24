# R.exe 원격 참가자 허용 설정 — CP1562

**판정 보강(1563): 아래 전투14·PlayerKnown 관측은 로그인 단계 진입이다. 실제 시작 타이머 종료·저장 허용·활동 수신까지의 시작 완료 검사는 [1563](../testing/cpp-meta-login-race-1563-20261224.md)에서 보강했다.**
새 R.exe는 기본적으로 기존 LAN 주소만 수락한다. 직접 IP로 다른 네트워크의 서버에 접속할 때 서버 운영자가 `rootAllowRemoteConnections=1`을 명시하면 유니캐스트 IPv4 참가자를 수락한다. 이 설정은 원본에 없던 11.01 확장이고 기본값은0이다.

게임 자료를 읽을 수 있는 작업 폴더의 `d/user.cfg`에 다음과 같이 지정하고, 새 빌드의 `R.exe lan`을 그 폴더에서 실행한다. 게임 실행 파일 옆의 R.exe를 쓰며 원본 R.exe로 대체하지 않는다. 서버 설정/저장/로그는 해당 실행의 사용자 자료 정책을 따른다. 시험용으로 실행할 때는 `NETSTORM_USER_DATA`를 별도 폴더로 지정한다.

```ini
rootMode=1
useIPAsLanProtocol=1
rootServerBasePort=6800
rootServerBroadcastPort=8998
rootAllowRemoteConnections=1
```

시작 로그의 `RemoteConnections=1`로 실제 설정 적용을 확인할 수 있다. 서버를 중지한 뒤 값을0으로 바꾸거나 생략하여 다시 실행하면 기존 LAN 전용으로 돌아간다. 실행 중 설정 변경만으로 이미 열린 listener의 수락 범위를 바꾸지는 않는다.

클라이언트는 Multiplayer → Connect → Connect to Multiplayer Server에서 서버의 `IPv4:6800`을 입력한다. 다른 포트를 지정했다면 같은 포트를 입력한다. IP를 지정한 접속은 UDP 검색을 거치지 않는다. 원본 방식의 전투는 P2P이므로 서버 포트뿐 아니라 참가자의 `gameServerPort`(기본6799)에 대한 실제 도달성도 필요하다. 이 작업은 외부 중계·시그널링·계정 검증 서비스를 추가하지 않는다.

명시 원격 허용은 R의 TCP listener → 실제 accepted socket → CCh 이전과 1Ch 로그인 subnet 관문에만 적용한다. 비유니캐스트·IPv6는 수락하지 않는다. UDP 공지/진단 송신·다른 관리 소켓·폐기 7f/80 클라이언트 검증 정책은 유지한다. Wire/fort/설정 파일의 기존 인코딩은 바꾸지 않고 새 옵션 키만 추가했다.

## 검증과 남은 경합

HJOW-Athlon에서 Release 게임/R/집중 대상 빌드 종료0, 새 주소/로그인 경계3사례와 실제 WinSock5사례를 합한8/8·실패0이다. 테스트는 예약 공인 IPv4 바이트 기록을 실제 수락/로그인 helper에 전달하여 기본 거부·명시 허용·다시 기본값·비유니캐스트 거부를 검사한다. 외부 공인 서버에 접속한 시험은 아니다. 현재/마지막 디컴파일 PC는 HJOW-Athlon이며 기존 원문을 변경하거나 재생성하지 않았다.

`tools/cpp_direct_server_probe.py --mode root --remote-server --port 26180`의 실제 R 시작 로그는 `RemoteConnections=1`이다. 두 CPP Client가 입력한 비기본 포트로 메타에 로그인하고 준비/전투14·PlayerKnown을 관측했으며 둘 다 종료0이었다. 원본·fixture·AGENTS 해시는 불변이다. 원시는 `extracted/evidence/cpppj/remote-root-1562-root/`에 있다.

기본값0의 기존 UDP 경로는 **첫 실행26380에서 host 종료1·bot 종료0, 전투 시작 실패**였다. host는 메타33의 실제 Session에 Login 모듈이 없는 상태에서 고정 Login 수신을 호출해 `고정 Login 수신의 실제 현재 Login 미연결`로 종료했다. 다음 새 실행26580은 같은 제품/기본값에서 양쪽 전투/종료0이었지만 첫 실패를 해소한 증거로 세지 않는다. 두 원시(`remote-root-1562-udp`·`remote-root-1562-udp-r2`)를 모두 보존했고 **CP-MPSTART-1/다음1563**으로 수신 종류/진입 주소·전환 순서 추적과 원문 관문 복원을 등록했다. 이 경합과 LAN 희생 결선 때문에 3차 목표는 계속 진행 중이다.

이번 Netstorm.exe SHA256 `cc36db160d953fdbf661016fe3e87d036d63e8c4654e70d80850914bbf81b402`, R.exe `228ec62e34371090df427cdabebb48940a807f34d1f5ffb52b9faabe03c3795b`. 최신 배포 ZIP1557/이전 전체 회귀1556은 갱신하지 않았다. [기계 판독 결과](../testing/cpp-remote-root-1562-20261224-results.json).
