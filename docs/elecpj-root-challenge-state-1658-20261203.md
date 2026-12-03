# E1658 — CCh 상태 생성자·최초 좌표

EL-9a4b의 `ChallengeState.cpp`(`958526d962a5fc5387d832d8fb24e7d302e7e914`)를 `elecpj/src/root/challenge-state.js`로 옮겼다. 실제2b80BYTE에서 두 DWORD→188BYTE 참가자40개→344BYTE 전투10개→연결40칸→카운터를 지우고 마지막+2b7c DWORD를 보존한다. 주변 view와 실제 폭 경계도 유지한다.

프로세스 최초 geometry는 원문 PE double/float 상수를 비트로 복원하고 sqrt·반경/중심/고리 반경·격자/고리·누적 각도의 float32 저장 위치를 유지한다. ring/grid0은 보존하며 전체 쓰기 뒤 initialized=1을 쓴다. 비영 초기화 관문 뒤에는 기존 좌표/정체성을 유지한다. CCh 재생성 때 geometry를 새로 만들지 않는다.

현재 CPP `ChallengeState.cpp`를 직접 링크한 콘솔 probe가 최초/0번 보존/비영 재사용3사례의 전체 상태와 좌표를162행으로 출력했다. JS의 전체2b80BYTE와 float32 IEEE 저장 비트가 모두 일치했다. fixture JSON에 CPP/probe/TSV SHA-256·MSVC14.52 x64·HJOW-Athlon을 기록했다. 원본 게임/GUI/소켓 실행 근거로 세지 않는다.

집중3/3(1.446초), 저장소 포함8/8(0.498초), lint와 Electron 전체566/566(549.462초)이 실패·취소·미실행0으로 통과했다. 전체566은 같은 E1658/1659 작업본이며 합산하지 않는다. Reset의 주변/마지막DWORD·폭 오류와 geometry 재사용/Reset 뒤 실패의 부분 효과도 검사했다.

증거는 Git 제외 `elecpj/out/e1658-challenge-state-cpp.tsv`, `e1658-focused.log`, `e1658-1659-focused.log`, `e1658-1659-lint.log`, `e1658-1659-electron-full.log`다. 재수집은 MSVC x64 `/std:c++20 /EHsc /utf-8 /Icpppj/src`로 probe와 `cpppj/src/root/ChallengeState.cpp`를 함께 컴파일한 뒤 새 TSV에 저장한다. 기존 fixture는 덮어쓰지 않는다. 웹 소스/번들은 변경하지 않았다.
