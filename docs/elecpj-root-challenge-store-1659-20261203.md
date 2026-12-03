# E1659 — CCh 실제 물리·token·통신 순회

EL-9a4c의 `ChallengeStore.cpp`(`958526d962a5fc5387d832d8fb24e7d302e7e914`)를 `elecpj/src/root/challenge-store.js`로 옮겼다. 같은 Root 표/Transport와 실제 미작성 입력을 공급하는 동기 allocator를 빌린다. 생성은 실제 독립2b80BYTE→E1658 생성자→비재사용 숫자 token 순서이며 현재 물리를 복사/재할당하지 않는다. 생존 물리 별칭을 새 CCh 할당 성공으로 만들지 않는다. 최종 OS allocator/서버 owner 연결은 후속인 adapt 경계다.

Root 초기화는 실제 모드·현재 로그/개수→원문 단일 프로세스 강제·0나누기/51칸 물리→1..count-1 생성/공개·index/flags·CHAL OR 순서다. 옵션/부분 배치와 실패 앞선 효과를 보존한다. 같은 geometry/processOwners는 재초기화에서도 유지한다.

Network hook은 상위 값을 복사하고 현재40개 token/실제 ReceiveOne await·동기 Flush를 연결한다. 정상 정리는0번 제외 현재1..50의 연결 close/0 후 소유 물리를 반납하며 orphan/0번을 추가로 지우지 않는다. 최종 반납은 사용자 callback 없이 자기 현재 별칭만 정리한다. 활동 Transport callback 중 정상/최종 반납은 거부한다.

집중5/5(1.949초), 상태 포함8/8(0.498초), lint와 Electron 전체566/566(549.462초)이 실패·취소·미실행0으로 통과했다. 현재 count·부분 할당/별칭 실패·await 뒤 다음 token·close 실패 뒤 앞선0·활동 guard/다른 owner 보존을 검사했다. 실제 CCh40token hook의 UDP Select→ReceiveOne→Flush와 정상 close도 실제 OS 루프백에서 확인했다.

전체566은 E1658/1659 공통 작업본이며 합산하지 않는다. 증거는 Git 제외 `elecpj/out/e1659-focused.log`, `e1658-1659-focused.log`, `e1658-1659-lint.log`, `e1658-1659-electron-full.log`다. 실제 CCh 전체 runtime/앱 서버·LAN 전투 완료로 세지 않는다. 웹 소스/번들은 변경하지 않았다.
