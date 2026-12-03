# E1637 — 서버 주소 문법과 로컬 주소 API

EL-9a2b의 AddressCodec·LocalAddressDevice API를 옮긴다. 근거는 cpppj `AddressCodec.cpp/.h`의 `455bf786597ef56b4105184b87411f512ab11e19`, `LocalAddressDevice.cpp`의 `8f8a9f2219a6bd45b9f7ca47bc928b36829b3e40`와 같은 `platform/LanIpv4Name.cpp`다. 아직 실제 OS 어댑터 조회/이름 조회나 TCP/UDP 소켓은 연결하지 않았다.

Windows의 실제 Ws2_32.inet_addr를 Python ctypes로 호출해85입력의 DWORD/network BYTE를 수집했다. 수집기는 inet_addr만 호출하며 WSAStartup/소켓 생성/DNS 함수/게임은 실행하지 않는다. 수집기는 `elecpj/tools/probe-root-inet-addr.py`, 고정 자료는 `elecpj/tests/fixtures/root-inet-addr-windows-20261203.json`이다. 이는 현재 Windows 숫자 API 관측이며 옛 게임 CPU나 전체 CPP AddressCodec의 실행 관측으로 세지 않는다.

다른 OS에서도 같은 결과를 내도록 축약/10·8·16진수·범위 초과·끝 공백/NUL·단일 space 특례를 구현했다. invalid와 broadcast가 같은 FFFFFFFF라는 원문 값도 그대로 유지한다.20BYTE 부모는79BYTE 지역 복사/80BYTE 물리 범위·현재 프로토콜/flags·network endian 포트·IPX 단일 dot 분기를 원문 순서로 사용한다. 단일 dot은 숫자 IPv4 축약보다 IPX 분기가 먼저이며, network strtol의 시작이 dot 자체라0인 동작도 유지한다.

서식은 실제5×30BYTE 고리를 빌리고 고리 재사용 후 이전 view의 반환 당시 폭/NUL/잔여가 바뀌는 계약을 보존한다. 범위 실패도 buffer[0]=0/고리 증가 뒤에 발생한다. Bind의 문자열 반환만 즉시 소유 복사한다.

로컬 주소 장치는 실제 반환 순서의 Up 어댑터/IPv4 중 loopback·RFC1918·link-local의 첫 주소만 선택한다. 성공은 전체20BYTE를 지운 뒤 family/IP를 쓰고 실패는 family WORD만0으로 쓴다. 명시 이름의 첫 조회도 공용 주소를 LAN으로 대체하지 않으며 실패는 IP0이다. 빈 이름은 OS 장치를 요구하기 전에 거부하고 비동기 Promise를 정상 동기 IPv4로 취급하지 않는다. 숫자 주소의 파싱 성공이 네트워크 연결 허용을 뜻하지 않으며 실제 SocketDevice도 LAN 범위를 검사해야 한다.

집중6/6(최종0.612초)과 전체 Electron lint가 통과했다. 실제 Windows85행·전체20BYTE·포트/flags/IPX/wildcard·고리 별칭/실패 접두·현재 이름/공용 거부·Up/선택 순서/실패 tail·Bind 반환·UTF-8 지역 바이트/비정렬 필드/LAN 경계를 확인했다. 이름/어댑터는 명시 장치 입력이며 실제 OS 조회나 루프백 연결로 세지 않는다. 실제 OS/최종 서버 owner는 후속이다.

Electron 전체447/447(361.877초), 실패·취소·미실행0을 통과했고 최종 대응표/경계57파일·직접 throw29곳을 확인했다. 웹 소스/운영 번들은 바꾸지 않았다. 정기 웹 최신은E1636 Node26 7,143/7,143·E1632 Node22 7,143/7,143이며 다음E1640에 Node26→Node22를 수행한다. 새 Windows 숫자 관측은 Electron 전용 고정 자료이며 웹 fixture manifest1,340항목에 넣지 않는다. 증거는 `elecpj/out/e1637-inet-probe*.json`, `e1637-address-focused*.log`, `e1637-lint.log`, `e1637-electron-full.log`다.
