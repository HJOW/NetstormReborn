# E1747 — NoWorld Deck 저장 부모 연결

EL-9c3c2b3의 기존 순수 Deck writer를 실제 NativeFortProductionDeck과 고정 반환 stream에 연결했다. `snapshotNativeFortDeck`은 한 동기 호출의 Deck/stream을 빌리며, 자연 Client와 facade의 `saveFortDeck(slot, restrictions)`는 같은 Player·Pool·현재 금지표를 사용한다. World/loaded를 준비하거나 기존 Session 저장 관문을 완화하지 않는다.

## 현재 값과 저장 수명

현재 manager 진단은 Template.cpp `tm` 0x4c4, 인라인 용량 진단은 memstream.h `pos+length <= alloc` 0x24로 중앙 표시 장치에 전달한다. 진단 정상 복귀 뒤 원문 부모가 현재 manager를 다시 조회한다. owner는 고정 slot의1~8 또는0이며 Refresh/Get을 끝낸 뒤 현재 manager로 Deck 섹션을 생성한다.

count 헤더는 낮은 BYTE를 일반 writer로 쓴다. 이후 각 항목의 앞4BYTE를 인라인으로 쓰고 다섯째 런타임 BYTE는 저장하지 않는다. 반복 조건은 같은 블록의 현재 signed count이며 각 BYTE를 먼저 읽고 그 쓰기의 용량 진단을 진행한다. 반환 stream은 current 선택이 바뀌어도 교체하지 않는다. 예외 전에 진행한 갱신/쓰기/선택을 되돌리지 않는다.

## 대조와 제품 연결

E1746에서 확보한 수정 없는 공개 CPP SnapshotNativeBattle 접두31사례/124행을 재사용했다. fixture와 수집 당시 입력/프로브/수집기/CPP 해시는 변경하지 않았다. 새 `native-fort-deck-writer-support.mjs`는 보존된 기존 입력을 복제하고 실행 대상만 새 제품 writer로 바꾼다. 전체352BYTE·Deck 저장 접두·trace·부분 실패·뒤따른 Terr00 생성 증거를 모두 비교하며 새로운 CPP 관측으로 세지 않는다. fixture SHA-256은 `1110aa8db9dc95ce3a043cf4d44995db7bb43a3b8679a769d12416a0fabe4b20`이다.

별도 실제 Template/Deck 검사에서는 manager0 진단 뒤 slot2의 실제 manager로 복구해 Player1 블록을 저장하고, 진단 예외 때 블록을 보존하는지 확인했다. 헤더 뒤 State로 current를 바꿔도 Deck에 쓰는지, 용량 진단이 type/chance/count를 바꾸면 진단 전 캡처한 type과 진단 뒤 현재 chance/count를 사용하는지도 확인했다. 원문 부모 자체의 기존 x86 대조는 웹 `fort-snapshot-basics.test.mjs`에 유지한다.

자연 일반 Fort 준비 뒤 World 없는 실제 Client/facade에서 현재 무료 기술 설정과 같은256DWORD 금지표를 사용해 Deck 저장을 실행했다. 같은 블록/토큰·State·다음 State를 보존하고 런타임 BYTE를 생략한5BYTE 결과를 확인했다. 최종 Client 반납 뒤 새 저장 요청은 거부한다. 게임/GUI·공격/포획/희생/승리는 실행하지 않았다.

## 검사

집중4/4(3.8108515초), Node22 집중3/3(1.1700954초), 관련63/63(21.3441803초), 웹 분리2/2(2.263322초), lint를 통과했다. Electron renderer/host 빌드는45.011/10.652초에 성공했고 번들은6,357,214BYTE다. 정기 Electron 전체973/973(370.7635703초)을 통과했다. 모두 실패·취소·미실행·todo0이다.

다음 정기 전체는 Electron E1750·웹 Node26 E1748·Node22 E1752다. 공유 웹 소스/번들은 변경하지 않았다. NativeFortSnapshot은 기술/Core·SP(b4), 객체/지형과 전체 저장/Notify(c~d)가 남아 partial이며 대응표 상태 수는211행 port98/adapt25/partial5/todo70/skip12/-1을 유지한다. 웹 경계57파일/직접 throw29곳·15파일도 유지한다.

Git 제외 로그는 `elecpj/out/e1747-{focused,node22,lint,build,related,separation,electron-full}.log`다.
