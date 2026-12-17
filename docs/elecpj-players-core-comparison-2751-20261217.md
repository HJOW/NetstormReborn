# E2751~E2752 Players 레벨 차이 판정

E2751 개발판 두 창의 실제 Player Core·복원 장부와 메뉴를 상태 주입 없이 수집했다. 호스트는 자기 Core `01000000000000000200`·피어 Core 0, 피어는 호스트 Core 0·자기 Core `01000000000000000200`을 읽었다. 양쪽 장부의 두 행은 모두 0이고 표시 레벨은 각각 `[1,0]`·`[0,1]`이다. 정규화한 실제 관측은 `elecpj/tests/fixtures/players-lan-core-2751.json`, 원 보고서는 `extracted/e2751-players-core-dev/report.json`(SHA-256 `713c155fcaba05600d1e4285840ed21b3fcdf096648b9fdaa681ebae8ab24122`)이다.

E2752에서 실제 Core 복원 호출의 전후를 관찰했다. 호스트 7회·피어 5회 복원에서 해당 장부와 복원 전후 Core는 0이었다. 이후 메뉴 시점의 자기 Core만 비영이었고 원격 Core는 0이었다. 각 창은 정상 종료0, 오류·외부 HTTP 0이다. 기록은 `extracted/e2752-players-core-trace/report.json`(SHA-256 `1ecd462e6236847deb958993dd535ee15992737a00d6c6403f9be8fc2263d8c2`)이다.

기존 cpppj 실제 세 창 E2193의 Session 원본에서도 각 창의 자기 Core만 비영이고 나머지 두 Core는 0이다. cpppj `RawCampaignSession::BindGameMenus`는 Player `+0x6c`의 10BYTE에서 레벨을 계산한다. 별도 E2396 실제 TYPE 표를 사용해 두 관측의 입력을 계산하면 CPP 세 창은 각각 `[1,0,0]`·`[0,1,0]`·`[0,0,1]`, Electron은 위 표시값과 같다. 공통 계산은 원본 92행 검사로도 검증했다. E2193과 E2396 및 Electron은 **서로 다른 실행**이며 동일 시드·전체 입력 재생은 아니다.

따라서 이번 새 로컬 전투에서 레벨 차이는 메뉴가 다른 값을 임의 생성한 결과가 아니라 각 Client의 현재 Core 차이로 설명되며 cpppj의 기존 실제 관측과 같은 패턴이다. 메타 참가자 정보나 저장 복구 장부가 채워진 경우까지 일반화하지 않는다. 이번 범위는 수정하지 않는다.

Node26·22 Electron 관련 각 5/5, 웹 Player 원본 관측 각 8/8, Electron lint·대응표·경계 통과. 공격·포획·승리 및 편집기 배치는 실행하지 않았다.
