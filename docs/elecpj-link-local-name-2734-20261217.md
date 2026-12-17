# E2734 비동기 LAN 이름 해석의 외부 DNS 제거

LAN 소켓 이름 조회에서 OS DNS를 제거하고 숫자·자기 주소와 동일 링크 LLMNR/mDNS만 사용한다. 응답 이름·ID·출처·서브넷·패킷과 제한 시간·소켓 반납을 검사했다. Player 메뉴의 별도 동기 이름 조회는 다른 PC를 아직 지원하지 않으며 실제 다른 장치 확인도 남는다. [LLMNR 명세](https://www.rfc-editor.org/rfc/rfc4795.html) · [mDNS 명세](https://www.rfc-editor.org/rfc/rfc6762.html).

Node 26.13.0·22.23.5 관련 각 50/50 통과, Electron lint·빌드·대응표·경계 통과.
