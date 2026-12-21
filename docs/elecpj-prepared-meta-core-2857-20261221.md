# 메타 이탈 뒤 준비 Core 대여 수정(E2857)

EL-CP1518-1의 제품 수정과 생성자 검사를 마쳤다. 원본 정리가 직전 확정 phase29/33에서 Core1 선택을 생략하는데도 Electron 일반 전투 설치와 공유 테이블이 Player1의10BYTE만 요구하던 결함이다. CPP1518의 수정 범위는 `cpppj/src/client/RawCampaignSession.cpp:1161`과 [CPP 판정](testing/cpp-native-core-1518-20261221.md)을 대조했다. 웹은 GeneralBattle을 설치하지 않아 기능상①이나 공유 코드 변경 관문은 수행했다.

수정 전 실제 `cleanupClientStateWorld` → `prepareGeneralBattleStartPrefix` → 전체 RawCampaignSession 생성 경로에서 phase29/33의 정상 NULL을 거부했다. 반대로 그 자리에 Player1 Core를 잘못 남긴 입력은 허용했다. 새6검사의 최초 실행은 정상 두 경우·잘못 남긴 포인터 두 경우 등4실패/2통과였으며 `extracted/core-2857-before.log`에 보존했다.

공유 `preparedWorldCoreMatches`가 같은 Player 물리와 실제 모드/직전 phase를 판정한다. 일반 전투이면서 phase29/33일 때만 현재 NULL·Active0·playerKnown0·battleOwner0·templateOwner1을 요구한다. 일반 Fort는 기존 Player1+0x6c의10BYTE를, 메타 설치는 명시 Cached10BYTE를 계속 요구한다. 두 제품 경계가 같은 함수를 사용하며 Core·Player·owner를 검사 때문에 다시 쓰지 않는다. 생성자는 로그인 전 NULL을 그대로 빌리고 실제 로그인 수신의 복원을 기다린다.

검사는 실제 정리 뒤 정상29/33/일반6, 잘못 남긴 Player1/캐시/빈 뷰·Active/known/두 owner·다른 Player 물리와 일반 Fort의 NULL 거부를 다룬다. 기존 CPP24행 전체 관측 fixture는 변경하지 않았다. 메타 Cached와 다른 주소 거부도 보존했다. 공유 검사 첫 실행에서 명시 선택기의 undefined가 새 함수 기본 인자에 의해 Player1로 대체되는 결함을 발견했다. 생략된 인자만 기본 선택하도록 고쳐 기존 거부 단언을 유지했다(`core-2857-web-focused.log`·`-r2.log`).

관련 Electron69/69(최종 호스트/대응표 포함74/74)·웹 Node26 20/20·Node22 20/20·웹 공유 관문12/12, 양쪽 lint/build와 Electron 대응표·분리 경계를 통과했다. 웹 추적 번들은6,172,959바이트다. 상세 집계는 [JSON](elecpj-prepared-meta-core-2857-20261221.json), 원시 로그는 `extracted/core-2857-*`에 둔다. 일반 캠페인 typed Core 선택과 기존 PE/CPP fixture는 바꾸지 않았다.

**EL-CP1518-1·EL-10-02 전체 완료는 아니다.** 서로 다른 두 PC에서 메타 두 Client의 입력 중 시작·최종 전투14·입력 정리·정상 종료를 확인하는 항목은 EL-9-65와 함께 남는다. 같은 PC의 두 번째 gameServerPort 충돌(E2782)이 알려져 있으며 이번 생성자 성공을 실제 두 PC 시작 성공으로 확대하지 않는다. 공격·포획·승리·편집기 배치는 실행하지 않았다.

비회귀1단위이므로 Electron3/3·Node26 3/4·Node22 1/8이다. 다음은 Electron 정기 전체이며, 그 뒤 개발자 HTML 목록과 남은 최근 CPP 반영을 이어간다.
