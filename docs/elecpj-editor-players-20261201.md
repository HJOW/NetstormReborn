# Electron 편집 Player 초기화 — WB04-E1538

EL-8b2d2의 `o/RawEditorPlayers.cpp`를 `editor-players.js`로 이식했다. 기준 C++는 `fa7762f9e18ea0edf4242ddb308bde1873f64fb3`다. 이름·필드 쓰기·타입 필터·직접 생성 순서를 이 부모가 소유하며 실제 기술/Contained 생성 하위와 Session 조립은 EL-8b2d5/b3에서 연결한다.

번역 뒤 현재 Player 표의 owner1 이름(+0xc0)에 Human Player를 복사하고, Player 번역 뒤 현재 Client handle을 조회해 쓴다. owner2..8은 기술 부모를 먼저 선택하고 현재 Player 표의 레코드를 고정한다. +0x2c owner 쓰기 뒤 Computer 번역/서식(예약30) 결과를 +0xc에 전방 BYTE 복사하며 callback 후에도 같은 레코드를 유지한다. +0x50 flags는 그 시점의 현재 값에서0x100만 지우고3을 설정한다.

기술 부모 SID는 해당 owner 반복 동안 고정한다. 타입0부터 현재 signed typeCount를 매번 읽고 group10/theme5만 제외한다. 나머지는 `CreateContained(parent,type,0,4,0x10,0)`을 직접 호출한다. 기존 지급 여부를 검사하거나 반환 SID에 따라 후속 생성을 생략하지 않는다. 마지막 실제 finish가 없으면 실패한다.

## 검증

- 독립 `editor-players-x86.tsv` 원본666행 전부의 두 Player 표(각1,620BYTE)·두 handle·현재8값·전체 trace 일치. 명시 중단40건과 callback의 현재 표/타입 개수/기록 변이, CP1252/빈 번역, parent0/변경된 Player 기술 필드를 포함한다.
- 같은 호출을 반복하면 기술을 매번 직접 지급한다. 모든 타입이 제외되면 미연결 Create를 요구하지 않는다. format 누락과 물리 NUL 범위 오류에서 이미 쓴 owner/이름 prefix를 보존한다.
- 실제 ClientPlayerRecords/ClientSubscriberGlobals의 같은 Player/handle 주소에 쓰고, Contained callback이 Player의 기술 부모 필드를 변경해도 해당 반복의 캡처 SID를 유지한다. 서식 예약30을 출력 길이로 임의 절단하지 않는 것도 확인했다.
- 최초 긴 서식 검사에서 +0x2c owner가 보존된다는 기대를 잘못 두었다. 원문은 owner를 먼저 쓴 뒤 이름을 복사하므로 51BYTE 이름은 해당 필드도 덮어쓴다. 검사 기대를 실제 BYTE 순서에 맞춰 교정했으며 제품 코드는 변경하지 않았다.
- 집중3/3,0.494초(`elecpj/out/e1538-focused.log`), Node22.23.5 집중3/3,1.867초(`e1538-node22-focused.log`). Electron 전체132/132, 실패/취소/미실행0,28.560초(`e1538-electron-tests.log`). Electron lint 통과(`e1538-lint.log`).
- 정기 Node26.13.0 전체7,092/7,092, 실패/취소/미실행0,714.592초(벽시계715.825초). `elecpj/out/e1538-node26-full.log`·`e1538-node26-time.json`. 검사 중 공유 웹 소스를 고정했다.
- 대응표210행 원천 일치(todo174·port14·adapt9·skip12·-1), 호스트 경계59파일/직접throw29곳 동일. 완료 뒤 정기 주기는 v26=0/4(다음E1542)·v22=2/8(다음E1544)다.

제품 Edit Session에서 실제 기술 풀을 사용한 초기화와 UI 공개 증거는 후속이다. 웹 소스·운영 번들은 변경하지 않았다.
