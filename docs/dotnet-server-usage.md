# dotnetpj 로컬 서버 R.exe 사용법

`R.exe`는 로컬 네트워크(TCP/IP) 멀티플레이의 서버다. cpppj에서 다시 빌드한 11.01 서버를 dotnetpj 배포판에 함께 넣는다.
원본 게임의 `R.exe`는 쓰지 않는다. 외부 도메인·중계 서버에는 접속하지 않는다.

## 게임에서 열기·접속하기

메인 메뉴 → Multiplayer → `Connect!`를 누르면 `Local TCP/IP Battle` 선택 창이 열린다(2.397, 2.439).

- `Host Local Battle`·`Join Local Battle`·`Server Address`: 서버 없이 PC끼리 여는 LAN 대기실이다.
- `Find Multiplayer Server`: 같은 네트워크의 서버(메타)를 UDP로 찾고, 없으면 `Netstorm.exe` 옆의 `R.exe lan`을 실행해 이 PC가 서버가 된다. 설정 `rootServerExe`로 다른 파일 이름을 지정할 수 있다.
- `Connect to Multiplayer Server`: 서버의 `IPv4[:포트]`를 직접 입력한다(포트 생략 시 `rootServerBasePort`, 기본 6800). 마지막 유효 주소는 `options.cfg`의 `multiplayerServerAddress`에 저장된다(cpppj와 같은 키). 이름(DNS)은 받지 않는다.

## 다른 네트워크의 참가자 받기(서버 운영자)

새 `R.exe`(cpppj 1562 이후)는 기본적으로 LAN 주소만 받는다. 다른 네트워크에서 직접 IP로 들어오는 참가자를 받으려면 서버를 띄우는 작업 폴더의 `d/user.cfg`에 다음을 넣고 `R.exe lan`을 다시 실행한다(시작 로그 `RemoteConnections=1`로 확인). 0이거나 없으면 LAN 전용이다.

```ini
rootMode=1
useIPAsLanProtocol=1
rootServerBasePort=6800
rootServerBroadcastPort=8998
rootAllowRemoteConnections=1
```

원본 방식의 전투는 P2P라 서버 포트(6800)뿐 아니라 각 참가자의 `gameServerPort`(기본 6799)에도 실제로 닿아야 한다. 공유기 포트 전달 등 네트워크 설정은 사용자가 한다. 자세한 근거는 [cpppj 서버 실행법](exe/cpp-remote-root-server-1562-20261224.md).

## 직접 실행

```
R.exe lan
```

- `lan`: 로컬 네트워크 서버로 연다. 게임 데이터 폴더(`game-data`)를 작업 폴더로 두고 실행한다.
- 포트: TCP 6800(서버), UDP 8998(검색). 게임 클라이언트의 `gameServerPort` 기본값은 6799다.
- 끝내기: 서버 프로세스를 종료한다.
- `lan`은 게임이 자동으로 띄우는 용도라 약 15초 안에 로그인이 없으면 스스로 끝난다. 직접 띄울 때는 바로 접속한다(2.439 실측).
- 처음 실행할 때 Windows 방화벽 확인 창이 뜨면 개인 네트워크를 허용한다.

## 제약

- 멀티플레이는 PC 마다 게임 하나를 띄우는 것을 전제로 한다. 한 PC에서 두 개를 띄우면 두 번째의
  `gameServerPort`를 6799·6800이 아닌 값으로 둬야 하는데, 그러면 일반 실행에서는 상대 접속이 자기 자신에게 간다.
- 한 PC 시험은 검사 전용 옵션으로만 한다(일반 사용 대상이 아니다). 두 번째를 별도 `NETSTORM_USER_DATA`로
  `--test-peer-port 6799 --set "gameServerPort=6890"` 와 함께 띄운다. (DN 2.384)
