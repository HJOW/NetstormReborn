# E1657 — Root 존·친구 목록과 실제 TCP 응답

EL-9a1e1의 `RootDirectory.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`)를 `elecpj/src/root/root-directory.js`로 옮겼다. 실제2b80BYTE CCh view의1..39 활성 수/평균·0번/비활성 포함 subscriber 검색·40칸 전송 token을 구별한다. 같은 실제 표에16h/0Fh observer·버전1·가변 길이와 NULL 가능한16h 수신기를 등록한다.

종료→14BYTE 요청→전체51칸 현재 활성 수·복귀형 진단→IMUL 하위DWORD/signed 나눗셈 추천·현재 maxPlayers→존3BYTE 통계→존/요청 순서 친구 최대16개→실제 응답 순서다. signed BYTE 친구 수·중복 subscriber·ff 미작성 영역을 유지한다. 제공 CPP의 서버 목록 vector는 길이0이므로 임의 목록을 만들지 않는다. wire10.71과 제품 표시11.01은 구별한다.

음수 응답은 같은 connection을 빌리고 Send await 뒤 현재 sender로 pending을 성공/예외 모두 닫는다. 일반/Challenge 복합 sender도 현재 표/실제 CCh의 token을 사용한다. 최종 길이는 실제 Send의0Fh observer가 쓴다.

집중5/5(0.646초), 후속 통합26/26(0.798초)·lint를 통과했다. 실제 TCP에서는 같은 listener/pending/16h receiver가23BYTE 응답을 보내고 pending/OS를 닫는 것을 확인했다. 원문 view/정수 추천·현재 옵션·친구16/중복/signed·종료/빈 존 진단과 송신 실패 뒤 현재 sender로 닫는 계약도 검사했다. 전체 서버 앱/로비·LAN 전투 완료로 세지 않는다.

증거는 Git 제외 `elecpj/out/e1657-focused.log`, `e1651-1657-focused-final.log`, `e1651-1657-lint.log`다. 실제 CCh runtime/최종 서버 owner는 후속이며 웹 소스/번들은 변경하지 않았다.

최종 Electron 전체558/558(620.345초)이 실패·취소·미실행0으로 통과했다. 같은 E1654~E1657 작업본 전체 수치이며 단위별로 합산하지 않는다. 전체 증거는 Git 제외 `elecpj/out/e1655-1657-electron-full.log`다.
