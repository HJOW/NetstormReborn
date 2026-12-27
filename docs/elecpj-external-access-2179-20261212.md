# Electron 외부 접속 경로 감사 (E2179)

Electron의 제품 소스 `elecpj/main`, `elecpj/preload`, `elecpj/src`, `elecpj/app`과 공유 `webpj/www`의 주소·네트워크 호출을 정적으로 살폈다. 원본 자료 안의 주소는 접속 사실과 구분한다. 아래는 LAN을 포함해 발견한 경로이며, Electron이나 OS 내부의 모든 네트워크 동작을 패킷 캡처로 증명한 것은 아니다.

| 경로 | 조건과 범위 |
| --- | --- |
| 도움말·Tell 링크와 창 탐색 | 링크 또는 창 탐색이 요청한 `http:`, `https:`, `mailto:`는 기본 브라우저·메일 처리기에 전달된다. `file:` 등은 전달하지 않는다. 자료에는 과거 Netstorm HQ, Activision, Titanic 및 `bugs@titanic.com` 등의 주소가 남아 있다. [웹 자료 목록](webpj-external-access-20261105.md)은 당시 조사 범위이며 새 언어 전체의 완전한 목록이라는 뜻은 아니다. 호스트의 창 열기 경로 자체가 사용자 제스처를 별도로 검사하지는 않는다. |
| LAN 이름 해석 | E2734에서 비동기 LAN 소켓의 OS DNS 질의를 제거했고 E2753에서 Player 메뉴의 동기 이름도 같은 링크 로컬 조회에 연결했다. 숫자·자기 이름은 로컬에서 처리하고 상대 이름은 TTL 1 LLMNR/mDNS만 질의하며, 같은 인터페이스·서브넷의 사설 IPv4 응답만 허용한다. 동기 Player 경로는 main과 화면을 최대 2.5초 기다리게 하며 시간 초과 worker를 반납한다. 원문 주소 파서의 단일 점 IPX 판정은 유지한다. 같은 PC의 모의 응답과 개발·배포 IPC를 확인했으며 실제 다른 PC는 UV-5에 남는다. [동기 경로](elecpj-sync-lan-name-2753-20261217.md) · [이전 E1703 관측](elecpj-lan-name-external-access-1703-20261204.md) |
| 로컬 LAN TCP/UDP | 실제 서버 검색·접속은 LAN 주소 정책을 적용하고 검색에는 UDP broadcast를 사용한다. listener는 LAN 수신을 위해 여러 인터페이스에서 열릴 수 있다. 공인 IPv4의 TCP는 아래 직접 접속을 고른 경우가 아니면 장치에서 거부한다. |
| 다른 네트워크 참가자(E3028, 2026-12-26) | **나가는 접속:** 사용자가 Connect to Multiplayer Server에 숫자 IPv4를 입력한 경우에만 그 주소, 그리고 그 서버에서 시작한 전투의 상대 주소로 TCP 접속한다. 유니캐스트가 아닌 주소와 도메인 이름은 거부한다. **들어오는 접속:** 내장·단독 서버의 TCP 포트(기본 6800)는 기본으로 다른 네트워크의 참가자를 받고 `rootAllowRemoteConnections=0`이면 같은 네트워크만 받는다. 직접 접속한 방장의 전투 포트(기본 6799)도 받는다. UDP 검색·공지, LAN 대기실, 원격 명령 소켓은 계속 같은 네트워크만 쓴다. 중계·시그널링 서버는 없다. [사용법과 끄는 방법](elecpj-standalone-server-usage.md) |
| 단독 로컬 서버(19차, E2987) | `elecpj/server/netstorm-server.cjs`는 게임 내장 서버와 같은 `main/local-root-service.js`·`root-server-worker.js`·`src/root` 본체만 일반 Node로 실행한다. 새 네트워크 코드는 없으며 TCP listener/검색 UDP만 연다. 서버가 먼저 외부 주소로 접속하는 일은 없고, 참가자를 받는 범위는 위 행과 같다. |
| 선택적 로컬 MCP | 명시적으로 실행한 MCP 도구는 고정된 로컬 `127.0.0.1` CDP 포트의 `/json`과 같은 포트의 게임 페이지 WebSocket만 발견한다. MCP는 게임 제어를 위한 강력한 로컬 도구이므로 신뢰하는 클라이언트에만 제공해야 한다. 이는 도구를 통한 임의 조작까지 무해하다는 뜻이 아니다. |
| 자산·글꼴·모드 | 게임 데이터와 일본어 글꼴은 `netstorm-app://game/`에 매핑된 로컬 파일을 읽는다. 공유 웹 소스의 Google Fonts 주소는 웹용이며 Electron은 로컬 글꼴 제공자를 사용한다. 모드 실행기 소스도 같은 앱 출처에서 읽고, 모드 iframe은 별도 `connect-src 'none'` 정책을 사용한다. [CSP 제약](elecpj-content-security-policy-2177-20261212.md) |
| 구 검증·업데이트·보고 | 구 클라이언트 검증용 7F/80 패킷은 LAN TCP 송수신과 UDP 수신에서 차단한다. 제품 소스에서 Electron 자동 업데이트나 충돌 보고 업로드를 시작하는 호출은 찾지 못했다. 과거 오류 보고 메일 주소는 자료 내 링크이며 자동 메일 전송이 아니다. |

정적 검색은 주소 문자열과 `fetch`, WebSocket, EventSource, XMLHttpRequest, DNS, `openExternal`, TCP 연결, 자동 업데이트·충돌 보고 호출을 살폈다. 선택적 MCP의 고정 `@ohah/electron-mcp-server` 배포 코드에는 일반 HTTP/WebSocket 라이브러리도 포함되므로 문자열 존재만으로 접속 여부를 판정하지 않았고, Netstorm 발견 래퍼의 로컬 제한을 함께 확인했다. 빌드·개발 도구와 npm 의존성 설치 과정의 접속은 제품 게임 실행과 구분한다.

Node26 집중 검사에서 LAN 이름·TCP/UDP·MCP 37/37과 웹 외부 접근 검사 7/7이 통과했다. 실제 창의 외부 프로그램 전달 대체 관찰은 [E2178](elecpj-navigation-permission-2178-20261212.md), 일반 모드 실행과 의도된 CSP 차단은 [E2177](elecpj-content-security-policy-2177-20261212.md)이다. 검사에서 원격 DNS나 구 공식 서버에 접속하지 않았다.

> 2026-12-28 보정: Chromium의 맞춤법 사전 내려받기가 이 목록에서 빠져 있었다. [E3044](elecpj-external-dictionary-3044-20261228.md)에서 없앴다.
