# E1899 — 복구 실패 Return의 Native 이탈 후처리

2026-12-11 HJOW-Athlon, 선행 `63dfbb0bb`(E1898). g2b·g2와 상위 g의 구현/검증을 완료했다. 웹 Node22 정기 전체도 통과했다. 실제 게임 창은 열지 않았다.

## 원문과 구현

CPP `UberReconnect.inc`의 `!mission_`를 실제 Guide 현재값에 연결해 Ready·전투 모드여도 미션 World는 LAN 서버를 인수하지 못하게 했다. 거절 때 current15를 이전 값으로 되돌리고 기존 공통 실패 큐를 사용한다.

CPP `RawCampaignSession.cpp:4218`의 일반 이탈은 현재 사제의 두 번 조회·신전 보유 단락·알려진 Player의 SP/현재 신전 TYPE 가격·이동 불가·팀 종료/flag(0)를 같은 실제 World에서 판정한다. 불허 또는 reason9이면 현재 Core의 unsigned WORD를 0/32700 경계로 변경하고 매 원문 위치에서 Core getter를 다시 읽는다. 초기 이탈의 버리는 getter도 보존한다. 현재 Template owner의 Native CoreData 쓰기→다시 읽은 owner의 Changed→초기 이탈 상태10→현재맵 전체 저장 순서다. 저장 실패의 앞선 Core 변경은 되돌리지 않는다.

LAN 전용 판정/패널티와 Native 저장 어댑터는 `elecpj/src/network`에 둔다. 공유 Session에는 현재 원문 TYPE 주소 매핑의 일반 조회만 추가했다. 기본 웹의 전투 이탈 동작은 변경하지 않는다.

실제 Return 첫 검사에서 기준 CPP/웹 Warning 공장이 상태10을 거절하는 기존 미연결을 발견했다(원문 MessageGump의 완료10 본문은 이미 구현되어 있음). Electron 호스트가 명시한 경우에만 그 본문/Style·10초 기한·현재 Gump serial을 허용한다. 기본 웹 공장의 종류10 거절은 유지한다. 이후 시험의 편집 UI4 기대도 일반 Fort의 안정 State6으로 바로잡았다. 실패 실행은 `extracted/elecpj-leave-finalize-product-1899.log`·`extracted/elecpj-leave-finalize-focus2-1899.log`에 남긴다.

## 집중 결과

- 순수 판정/WORD·기한/표시 검사27/27·409.8166ms.
- 실제 원문 Return 단추→Core 카운터 변경/완료 안내→checkpoint 삭제→이전 World 반납→새 일반 Fort State6, 1/1·9,722.8651ms.
- 최종 호스트 배치 집중62/62·37,675.8206ms. 후보 reload/미션 인수 제외와 실제 두 Client/시작 질문·기존 팀/기권 판정·일반 이탈·메시지 수명도 포함한다.
- Node22 집중62/62·49,027.8793ms. 양쪽 빌드 통과: 웹72,024ms·6,077,384바이트, Electron 렌더러51,438ms·호스트15,860ms·7,527,082바이트.
- 대응표 웹1,160행/오류0·Electron226행/원천 일치, 고정 base/status 유지.
- 경계 표지를 검토 후 갱신했다. 56파일·직접 throw28곳/14파일은 유지하고 `netstorm.js` 원문 해시만 바뀐다.

Return 뒤 새 Fort 안내의 인라인 `MoveDialog,br`은 기존 미연결 진단을 냈다. 이 검사에서 새 Fort의 상태/저장/정리를 확인했으며 안내 창 최종 배치 완료로 합산하지 않는다. EL-8b3a2f에서 별도로 연결한다. h 프레임 감시·i 전체 복구·독립 두 앱은 아직 남았다.

## 정기 회귀와 마감

웹 Node22 v22.23.3 전체7,220/7,220·619,042.8759ms(실패/취소/skip/todo0)를 통과했다(`extracted/webpj-full-node22-1899.log`). 최종 양쪽 lint·경계 검사도 통과했다. 다음 정기 전체는 Electron E1901·웹 Node26 E1902·웹 Node22 E1907이다. 다음 작업은 h 입력 뒤 연결 감시/로그인 타이머 1회이며 i 전체 복원·독립 두 앱과 Fort 안내 MoveDialog 배치는 별도다.
