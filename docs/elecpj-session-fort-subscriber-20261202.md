# Electron 실제 Session Subscriber 접합 — WB04-E1548

EL-8b2d5b의 `ReadExistingEditorSubscriber`와 신규자료에서 공유하는 등록/쓰기 장치를 `elecpj/src/editor/session-fort-subscriber.js`에 연결했다. CPP 기준은 `RawCampaignSession.cpp`의 `c7cc50ab025acaf574988e8ebceebfaff79435ed`, `RawCampaignNewFort.inc`의 `a6a0657add0f4d33979812867d53a9e0124a2b3b`다.

같은 Template9의 Select 반환 manager/노드/생성 수명을 유지해 실제 handle64BYTE와 Client mySubscriber에 읽는다. 마지막 등록 helper의 Config/진단 함수는 값으로 복사하고 ID 생성은 실제 Client의 같은 CRT·subscriberIdInitialized DWORD·시각/clock/로그에 연결한다. 알려진 ID와 등록 설정이 읽힌 경우에는 CRT/시각/로그 장치를 요구하지 않는다. 임의 CRT나0 초기화 성공으로 대신하지 않는다.

신규 쓰기는 인자로 캡처한 ID와 물리 이름을 유지하며 등록 후의 현재 manager와 Create 반환 stream을 쓴다. 등록이 실제 mySubscriber를 바꾸어도 이미 캡처한 파일 ID를 바꾸지 않는다. 파일에 ID/이름을 읽은 뒤 등록이 실패하거나 handle이 짧아 실패하면 앞선 ID·복사BYTE·stream pos·CRT 효과를 보존한다. 외곽 이름 설정·제목·World/loaded는 이 함수가 앞당기지 않는다. 원문의 `registeredSubId` 읽기와 `registerdSubId` 쓰기 오탈자도 보존한다.

## 검증

- 실제 Session owner 생성자 구간·같은 ClientSubscriberGlobals/ClientRandomGlobals·Template를 사용했다. 알려진ID와 등록된ID의 시간/CRT 무소비, handle의 NUL/꼬리 보존과 같은 stream pos를 확인했다.
- 기존 `subscriber-id-generate-x86.tsv`1,024행 중 실제 CRT/변이없음 **720행**을 Session의 실제 파일 읽기/등록을 통해 대조했다. 연속 호출별 ID·현재 CRT/초기화DWORD·선택된 time/clock 호출은 원본 출력 열과 일치했다. ID 알고리즘을 시험에서 복제하지 않았으며 게임 난수는 변하지 않았다. fixture SHA-256: `1955ae6371f73b1213b5f81b38da18b36b65fe35bc62bed4b8dabaa988ed29ee`.
- 신규쓰기의 캡처ID와 등록ID가 다를 때 실제 Template에 전자가 저장됐다.64BYTE 이름의 NUL 쓰기 실패 뒤 ID·전체handle64BYTE·pos70을 보존했다. 등록이 선택됐는데 Client CRT 소유자가 없으면 이미 읽은ID/이름을 남기고 실패했다.
- 최초 시험은 같은BYTE의 Buffer/Uint8Array를 strict 비교해2건 실패했다. 시험의 관측형만 Uint8Array로 통일했다. 제품 연결의 원본720행은 최초에도 통과했다.
- Node26 집중 **3/3**(5.393초, `elecpj/out/e1548-focused.log`), 최종 누락장치 검사까지 포함한 Node22 집중 **3/3**(10.768초, `e1548-node22-focused.log`), Electron 전체 **153/153**·실패/취소/미실행0(26.384초, `e1548-electron-tests.log`), Electron lint 통과(`e1548-lint.log`).

같은 기간 E1544의 Node26·22 전체 각7,093건을 순차 완료했다. 이번 정기 차례인 Node26 E1548 전체도 그 뒤 별도로 실행 중(`extracted/webpj-e1548-node26-tests.log`)이며 결과는 완료 후 인계에 추가한다. 공유 웹 소스·번들·기존 fixture·원본/CD는 변경하지 않았고 게임/GUI를 실행하지 않았다.

전체 기존/신규 편집 Session 설치·현재 이름/등록 IPC·제품 입력은 여전히 후속이다. 다음은 CoreData 읽기·World 일반 Fort child와 실제 설치 모드다.
