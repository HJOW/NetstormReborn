# 편집 저장 후 메인 메뉴 복귀 부모 — WB04-E1569

cpppj `client/EditorSaveGoMain.cpp/.h`(b37bd01a56f529cf65cf8b015ae888b094885d6d)의 두 부모를 이식했다. `snapshotCurrentMap`은 최초 owner와 manager 존재를 읽고 manager0이면 뒤 장치를 요구하지 않는다. Battle 저장을 실행했을 때만 owner를 다시 읽고, 이후 현재 Fort 모드를 독립적으로 검사한다. Battle이 꺼진 경우 최초 owner를 유지한다. 각 하위의 현재 전역 변경·부분 실패를 보존한다.

`dispatchEditorSaveGoMain`은 명령020000cb의 보조 플래그를 제거해 식별하고 뗌은 소비만 한다. 사건의 두 번째 정수 `y`가 비영일 때만 실제 저장을 요구하며 정상 복귀 뒤 실제 `ClientLocalStateGlobals.state().next`의 첫 DWORD를3으로 쓴다. No는 저장 장치 없이 next3을 기록한다. 실제 next 물리는 도달한 store 위치에서 검사하고 나머지35DWORD를 보존한다. 저장을 실패나 성공 표시로 치환하지 않는다.

원본 `cpppj/tests/fixtures/editor-save-go-main-x86.tsv`는 변경하지 않았다. 개행만LF로 정규화한 SHA-256은 `6dce0bf479869104e0f85809b1c841655f79ea572e1a7486004f3a14b54e177e`다. 최초12열의 사건/현재180BYTE Template 헤더/전역/mutation/중단만 설치하고 뒤9열의 실제 출력과 비교했다. 두 x87 제어어의166관측·중단4건 전체에서 owner/모드·전체 헤더·next와 조회/저장 trace가 일치했다. 기대 trace로 실행 결과를 계산하지 않는다. 선택되지 않은 저장·manager0·다른 명령·뗌·저장 실패와 실제 State 인접 칸도 별도로 확인했다.

Node26 집중2/2(0.353초, `elecpj/out/e1569-focused.log`)·Node22 같은2/2(0.257초, `e1569-node22-focused.log`)·lint 통과다. 원본/클론 게임 창은 실행하지 않았다. 이 단위는 부모/API 이식이며 실제 제품 Save 확인 UI와 같은 Session 전체 저장 연결은 후속이다. 공유 웹 소스/번들·원본/CD 파일은 변경하지 않았다.

Electron 전체225/225(100.827초, 실패/취소/미실행0, `elecpj/out/e1569-electron-tests.log`)과 대응표210행/경계57파일·직접throw29곳/15파일, `git diff --check`도 통과했다. 같은 시기 E1568 웹 정기 Node26 전체7,108/7,108(727.925초)이 끝났고 그 뒤 Node22 전체를 순차 실행 중이다. 두 배포 번들은E1567 소스에서 고정했다.
