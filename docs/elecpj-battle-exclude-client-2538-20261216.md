# E2538 BattleInfo 제외 메뉴 현재 장치

`createClientBattleOptionMenus`는 제외 메뉴의 TYPE 별칭을 호출 시 현재 Session에서 읽고, 현재 Client의 전역 전투 옵션·TYPE·요구 에너지·생산 여부와 번역/설정 치환을 공유 메뉴에 전달한다. 정렬 문자열은 원문 표시 BYTE로 변환하며 설명은 치환 전후 각각 80BYTE 범위를 검사한다.

실제 Client 자산·공유 메뉴에 시험 Session을 연결하여 전역 제외를 바꾼 뒤 재조회, 별칭 제외 및 생산 조회를 확인했다. Session 미연결과 번역/치환 길이 초과도 검사했다. cpppj 독립 메뉴 관측을 포함한 Node 26.13.0·22.23.3 관련 각 12/12, Electron lint·renderer/host 빌드·대응표·경계 통과. 시험 Session은 대역이며 실제 메타 장면 및 제품 HUD 공장은 EL-9-46에 남는다. 게임 창은 실행하지 않았다. 기준 소스는 E2537 `94723bc7d`다.

정기 차수는 Electron 1/3·웹 Node26 2/4·Node22 7/8이다.
