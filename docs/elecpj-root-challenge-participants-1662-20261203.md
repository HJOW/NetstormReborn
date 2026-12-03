# E1662 — CCh 참가자 후속·전투 master·삭제

EL-9a4f의 `ChallengeParticipants.cpp`(`41e91d11e09ef2651afe8ec05fd9eae6727bee34`)를 `elecpj/src/root/challenge-participants.js`로 옮겼다. 같은 runtime의 실제 함수 표에 InitializePlayer·RecalculateBattleVersions·UpdateBattleMaster·DeletePlayer를 연결한다.

로컬 생성은 grid 위치의 실제 float32 비트 snapshot과 E1650 생성자 뒤 현재 marked/주소·버전/레벨을 쓴다. clock 뒤 변경된 identity/core 입력과 현재 요청 subscriber를 다시 읽는 순서, 주소 전체30BYTE 검사/첫NUL 쓰기를 구별한다. 선택 hook 실패는 앞선 생성자 쓰기만 남긴다.

버전 집계는 현재8명의+b4 signed 최대/-1 초기값과+b2 최소256을 쓴다. master는 각 진단 앞 flags snapshot으로 첫 비BADDIAG 후보를 고른 뒤 실제 안내→옵션/ready 초기화→현재 명단 변경→설명 순서를 await한다. 기존 master가 있으면 초기화를 추가하지 않으며 다중 master는 원문 진단 뒤 반환한다.

삭제는 불법/비활성 관문·진단 복귀 뒤 현재 valid 재조회→현재 전투 슬롯 제거/버전/master→현재 이름/이유 로그→188BYTE 전체0 순서다. 이유는 newchal→battle→disconnect 우선순위이며 로그는 기존 UTF-8 ProcessTrace 계약으로 출력한다. 연결 token의 실제 반납은 EndParticipant가 맡는다. 실패 뒤 로그/지우기/닫힘 성공을 만들지 않는다.

집중6/6(2.795초)을 통과했다. 현재 clock/grid/요청·주소 폭/선택 장치 실패, 실제 버전 집계·진단 flags snapshot·master/ready/설명·삭제 후 현재 로그/실패 앞 물리를 검사했다. 실제 RootRouting/17h와 같은 CCh 참가자 삭제/EndParticipant 본문을 함께 연결한 검사도 통과했다. 외곽 주소/OS clock과 전체 CCh/앱 서버 owner는 후속이다.

증거는 Git 제외 `elecpj/out/e1662-focused.log`다. 웹 소스/번들은 변경하지 않았으며 앱 LAN 전투 완료로 세지 않는다.

최종 집중 통합16/16(2.653초)·lint와 Electron 전체582/582(672.335초)이 실패·취소·미실행0으로 통과했다. 같은 E1660~1662 고정 작업본 전체이며 단위별 수치를 합산하지 않는다. 최종 근거는 Git 제외 `elecpj/out/e1660-1662-focused-final.log`, `e1660-1662-lint.log`, `e1660-1662-electron-full.log`다.
