# E1661 — CCh wire 작성과 실제 TCP 전송

EL-9a4e의 `ChallengeSend.cpp`(`2113a51ecce636d6bd2fd0e2bbc28891eb8c4172`)를 `elecpj/src/root/challenge-send.js`로 옮겼다. 실제 함수 표로 같은 runtime의 공유20h/22h 참가자·23h 전투/71h 설명, 지역1dh 로그인/17h Root 통지/7bh 주소/41h 메시지/명령 페이지·88h 길드 이름을 작성한다.

지정 폭/후행 보존·실제 첫NUL/종단 길이·UTF-8/raw BYTE·23h 기존 표시 bit2 OR와5000BYTE 같은 scratch를 유지한다. wire10.71과 제품 표시11.01은 구별한다.7bh는 BYTE 감김 뒤 signed 진단과 지역50BYTE 물리 범위를 적용한다.41h는 version3·객체/문자열/현재 subscriber 순서를 쓰고 실제 Send observer가 최종 길이를 정한다.

명령 페이지 객체의 중간3BYTE와 길드98BYTE의 미작성 입력은 명시 실제 동기 allocator에서 받는다. 빈 이름은 NULL과 구별하며 미연결을 임의0/빈 성공으로 바꾸지 않는다. 실제 host allocator/길드 장치와 전체 CCh/서버 owner 연결은 후속이다. 원문 memcpy/첫NUL/물리 실패 앞의 지정 쓰기도 유지한다.

집중5/5(3.422초)·lint를 통과했다. 전체 지정 field·이름40BYTE 실패·공유 OR/후행·버전/현재 subscriber·주소 진단/물리 범위·미작성 입력을 검사했다. 실제 CCh token의 TCP에서는1dh13BYTE 로그인 응답과41h observer가 완성한22BYTE 메시지 전체 wire를 전송했다. 이 시험의 wire 작성은 실제 본문이며 전체 CCh 로그인 정책 본체나 앱 LAN 전투 완료로 세지 않는다.

증거는 Git 제외 `elecpj/out/e1661-focused.log`, `e1660-1661-lint.log`다. 웹 소스/번들은 변경하지 않았다.

최종 집중 통합16/16(2.653초)·lint와 Electron 전체582/582(672.335초)이 실패·취소·미실행0으로 통과했다. 같은 E1660~1662 고정 작업본 전체이며 단위별 수치를 합산하지 않는다. 최종 근거는 Git 제외 `elecpj/out/e1660-1662-focused-final.log`, `e1660-1662-lint.log`, `e1660-1662-electron-full.log`다.
