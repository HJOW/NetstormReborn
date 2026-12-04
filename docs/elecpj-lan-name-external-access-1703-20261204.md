# E1703 — Electron LAN 이름 조회의 추가 접속 기록

이번 추가 경로는 main/lan-name-resolver.js → Node dns.promises.lookup(name, family4/all:false/order:verbatim)이다. 입력은 현재 최상위 문서에 발급한 LAN MessagePort의 resolveName 문자열이며, 지정된 외부 서버/도메인 목록은 없다. 프로그램은 resolver 서버 주소를 지정하거나 OS DNS 설정을 바꾸지 않는다. [Node 공식 설명](https://nodejs.org/api/dns.html#dnspromiseslookuphostname-options)처럼 OS 이름 조회 시설을 사용하므로 hosts 등의 로컬 자료로 끝날 수 있고, OS 설정에 따라 구성된 resolver와 통신할 수도 있다. 이를 네트워크 요청이 항상0인 기능으로 설명하지 않는다.

실제 게임 TCP 접속은 조회된 첫 IPv4가 loopback/RFC1918/link-local인 경우만 허용한다. 첫 주소가 public이면 다른 사설 후보를 찾지 않고10013으로 거부한다. wildcard/broadcast도 접속 대상이 아니다. 빈/79UTF-8 BYTE 초과/NUL은 OS 조회 전에 거부한다. renderer는 Node DNS 함수나 resolver 지정 권한을 받지 않는다. 실패 응답은 제한된 대응 오류이며 원본 클라이언트 유효성 검사 요청/응답0x7f/0x80 비활성화는 기존 TCP 송수신/프레임 필터에서 유지한다.

검사는 localhost와 정적 IPv4 문자열만 사용했다. C++ 실제 OS15관측, Node 집중13/관련67/lint와 실제 loopback hostname 접속/송수신을 통과했다. public/broadcast 숫자 문자열은 판정만 하고 해당 IP에 TCP/UDP로 접속하지 않았다. 원격 도메인이나 기존 검증 서버의 생존 여부를 조회하지 않았다. 이번 기록은 새 LAN 이름 조회 경계의 추가 기록이며 전체 Electron의 EL-13 최종 감사는 인계의 남은 작업을 따른다.

기존 웹의 자산/글꼴/외부 링크·모드 격리 기록은 [웹 외부 접속 문서](webpj-external-access-20261105.md)에 있다. Electron의 배포 글꼴은 기존 로컬 fonts 정책을 유지하며 이번 작업은 웹 배포물에 들어가지 않는다.
