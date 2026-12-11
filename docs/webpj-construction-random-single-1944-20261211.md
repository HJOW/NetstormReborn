# Native 장기 단일 난수 배치 — E1944

CPP `ClientConstructionGlobals::PlaceRandomSingle`에 따라 단일 배치를 실제 장기 Pool·해시·spot·TYPE·전역 게임 난수와 연결했다. 전체 MayPlace, 현재 청크 지역과 섬 owner, Factory·체력·가상 owner·Unpop/Repop/Pop은 같은 Native 저장소에서 선택한다. 지역 난수는 원문처럼 단일 배치 본문에서 소비하지 않는다.

실제 자산과 제품 Native 후처리 장치를 사용해 World 없이 빈 spot 거절, 실제 너겟 생성·Pop·전송, 다른 지역 거절과 현재 섬 owner 적용을 확인했다. 너겟 후처리는 같은 게임 난수를 소비하고 지역 난수는 변하지 않는다. Native 저장소·Farm·일반 지형 집중 및 연관 검사는 32/32다. 게임이나 별도 창은 실행하지 않았다.

첫 검사는 실제 Pop의 전송 장치를 금지한 탓에 실패했고 관측 장치를 연결했다. 이어 실제 너겟 후처리의 게임 난수 장치가 빠진 오류를 확인해 제품 Native resource 장치를 결합했다. 배치의 너겟 반복 부모·보상·영역·승천과 제품 자동 설치는 후속이다.

Electron Native Session 연관 2/2, 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,109,883바이트, Electron 번들 7,568,069바이트다.
