# Electron 실제 Client 저장 상태 reader — WB04-E1565

`makeClientSavedStateReader`는 CPP `SavedStateFileRead.cpp`(`452b8a9d4122f8104060daeb6d202a639041b463`)의 일반 파일 reader와 검증 이미지 reader를 같은 실제 Client 저장소에 연결한다. E1562 원본538관측 부모와 E1563 고정 사용자 파일/IPC를 재사용한다. 실제 재접속·질문 UI/선택 명령은 EL-9e에 남는다.

ClientLocalState의 restore owner/subscriber·이전 handle·source type·game ticks, 현재 ClientPlayerRecords의1620BYTE, CoreData의 별도9×16 메타데이터 장부와 실제 Core 초기화, ClientFortGlobals의 pending 이름을 원문 선택 위치에서 빌린다. 초기화된 Player/동맹은 기존 Native 공통 시작 자식이 만들며 reader 생성이 다시 초기화하지 않는다.

공유 `DwordBox`는 기존 숫자 `.value`와 같은 little endian4BYTE의 `bytes()`를 제공한다. 별도 숫자 사본을 두지 않아 직접 read의 부분 BYTE와 callback의 숫자 쓰기가 즉시 서로 보인다. GameAux의00595090도 기존 `savedGeyserCount` 숫자 속성과 같은4BYTE를 공유한다(CPP `SpellCount` 별칭). 나머지 전역과 값/폭·초기값 계약은 유지한다.

검증 이미지 경계는 효과 전에 정확976BYTE·서명·owner1~8·Fort 이름 NUL·8행 순서를 확인한다. 전체 사본을 고정한 뒤 실제 OS 파일 조회/open 없이 같은 Native 읽기 순서와 파일명 고리를 사용한다. 입력이 Player 출력과 겹치거나 Buffer 하위 타입이어도 별칭이 생기지 않게 `Uint8Array.from`으로 복사한다. Raw reader의 Core10 값 인자도 Buffer scratch에서 실제 사본을 만든다.

## 검증 범위

웹 관련74건은 숫자/DWORD 경계, BYTE 양방향 쓰기·상위 잔여, 같은 Client 시간 동기화 슬롯, 별도 GameAux 독립, 기존 Player/Fort/Core/LocalState와 보호 PE 초기값을 확인한다. Electron 관련15건은 원본538관측을 유지하고 실제 Client 파일 복원·중단 prefix/fd 반납·부재, 이미지 구조 거부/Buffer 입력과 Player 출력 겹침, Raw Buffer scratch의 Core 값 복사, 실제 checkpoint startup 옵션1의 파일 부재→벽시각→정상 완료를 확인한다. Node22 결합89/89(16.563초, `elecpj/out/e1565-node22-focused.log`)도 통과했다.

Node26 관련 웹74/74(4.741초, `extracted/webpj-e1565-focused.log`)·Electron15/15(2.133초, `elecpj/out/e1565-focused-final.log`), 양쪽 lint 통과다. 공유 소스 변경 뒤 두 빌드도 통과했고 새 전체 회귀를 수행 중이다. 실제 게임 창/프레임은 실행하지 않았으며 보호 원본/CD·기존 fixture는 변경하지 않았다.

Electron 전체203/203(98.558초, 실패/취소/미실행0, `elecpj/out/e1565-electron-tests.log`)과 renderer/host 빌드 통과다. 웹 번들은5,901,532BYTE·Electron5,921,708BYTE이며 한도 안이다(`extracted/webpj-e1565-build.log`·`elecpj/out/e1565-build.log`). 대응표210행은 port22·todo166·partial0이며 공유 경계58파일/직접throw29곳도 일치한다. E1564 Node26 전체7,098/7,098(664.215초) 뒤 E1565 새 공유 소스의 Node26 전체도7,101/7,101(666.666초, 실패/취소/미실행0, `extracted/webpj-e1565-node26-tests.log`)을 순차 통과했다. 다음 정기는E1568 Node26/22다.
