# Native 전투 너겟 반복 배치 — E1945

CPP `ClientConstructionGlobals::PlaceBattleNuggets`에 따라 같은 장기 건설 owner에서 전투 너겟 보충 부모를 조립한다. 현재 단일 모드 진단·boss 권한·벽시계 또는 PlayerBounds 지역 0 seed·현재 오벨리스크 TYPE을 선택하고 `RawFortFinishOwner.placeRandom`이 앞서 연결한 같은 실제 단일 배치를 호출한다.

실제 Native 저장소·제품 resource 후처리와 실제 자산으로 boss 벽시계 경로와 비boss 지역 경로에서 각각 너겟을 생성하고 전송을 관측했다. 집중·기존 계약 검사는 24/24이며 보스가 아니면 벽시계를 호출하지 않았다. 게임이나 창은 실행하지 않았다.

이 부모는 명시 호출 경로다. 제품의 자동 장기 owner 설치·Session 대여, 나머지 보상·영역·신전 상승, 실제 LAN 복구 검증은 남는다.

Electron Native Session 연관 2/2, 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계가 통과했다. 웹 번들 6,110,717바이트, Electron 번들 7,568,903바이트다.
