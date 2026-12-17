# E2735 Players 목록 본문

cpppj `RawGameMenus::Players`의 비미션 Player1~8 목록, 랭크·레벨·서버·관전자 표시와 메뉴 효과 순서를 Electron 독립 본문에 옮겼다. 각 단계에서 실제 Player와 전역을 다시 조회하며 효과 전에 고정되는 체크·메뉴 토큰은 보존한다.

기존 원본 관측 fixture `cpppj/tests/fixtures/player-list-menu-x86.tsv`의 530행 각각에 대해 반환과 전체 효과 순서를 대조했다. Node 26.13.0·22.23.5에서 Editor 메뉴 관련 검사 포함 각 5/5 통과, Electron lint·빌드·대응표·경계 통과.

현재 본문은 실제 일반 LAN 메뉴의 호출자가 없다. Client 장치와 F9·메뉴막대 결선 및 개발/배포 실제 LAN 관측은 EL-9-42에 남는다. 이 단위에서 실제 게임 창을 열지는 않았다.
