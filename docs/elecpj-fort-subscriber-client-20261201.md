# Electron Client 등록 Fort 저장 — WB04-E1536

EL-8b2b2의 FortSubscriberClient를 같은 Client 전역·Template·보호 파일 장치에 연결했다. 근거 C++는 `f261f530a7ebb0b4b811108519d63d4535d57a3e`의 `client/FortSubscriberClient.cpp`다. 신규 `fort-subscriber-client.js`는 Session이 없는 등록 메시지에도 사용하는 독립 API다. 제품의 Edit Session/IPC 호출 연결은 EL-8b3에 남는다.

ClientGameplayGlobals와 ClientSubscriberGlobals, ClientRandomGlobals의 같은 CRT, RawSurfaceStorage의 authority/gameAux·ownerMode·미션 링크, 실제 GameData와 CampaignTemplateStorage를 빌린다. 등록 설정 ReadInt는 Config.Get 복귀 뒤 현재 ID를 비교한다. ID가 -1이면 원문 생성기를 사용하고 원문 오타인 `registerdSubId` 설정 키도 유지한다. 이름 인자 null이므로 Change의 이름 설정/제목 경로는 선택하지 않는다.

Subscriber writer는 진입 ID를 보관한 뒤 등록 helper를 호출한다. helper가 현재 ID를 생성해도 앞서 보관한 -1을 파일 스트림에 쓰는 원문 부분 효과를 유지한다. 현재 manager·handle과 같은 섹션을 사용한 뒤 RawPlayerTemplateState.Changed를 실행한다. 숨김·읽기 전용·isMine·preventSave의 자연 관문을 통과할 때만 E1535의 일반 Template 저장과 보호 writer를 선택한다. 권한 변경과 실제 쓰기는 각각 직전에 현재 파일 장치를 다시 얻는다.

## 검증

- 실제 원본 TEST01의 검사 사본을 한글 임시 경로에 두고 같은 Template의 등록 이름/ID를 수정해 파일을 재읽었다. 보호 source는 보존했다. Session/World를 생성하지 않았다.
- 같은 ID 경로, 실제 CRT 생성 경로, 저장 억제/숨김/포트 모드, Config.Get 중 현재 ID 변경, 파일 쓰기 실패 뒤 메모리 부분 효과와 다음 저장을 확인했다. 생성 경로의 독립 기대는 ID87,625,992·CRT75,413,397이며 실제 파일의 보관 ID는 0xffffffff다.
- Electron 전체125/125, 실패/취소/미실행0,11.219초(`elecpj/out/e1536-electron-tests.log`). Node22.23.5 집중4/4,3.165초(`e1536-node22-focused.log`). Electron lint 통과.
- 정기 Node22.23.5 전체7,092/7,092, 실패/취소/미실행0,1,105.652초(벽시계1,105.808초). `elecpj/out/e1536-node22-full.log`·`e1536-node22-time.json`. 검사 중 공유 웹 소스는 고정했다.
- 대응표210행 원천 일치(todo176·port12·adapt9·skip12·-1), 호스트 경계59파일/직접throw29곳 동일. 완료 뒤 주기는 v26=2/4(다음E1538)·v22=0/8(다음E1544)다.

웹 소스·번들·기본 호출 그래프는 변경하지 않았다. 운영 Edit UI에서 해당 등록 함수를 호출하는 증거와 기존 Fort/신규 Fort의 실제 월드는 EL-8b2d·b3 후속 검증 대상이다.
