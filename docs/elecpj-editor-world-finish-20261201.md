# Electron 편집 월드 정리 — WB04-E1539

EL-8b2d3의 `o/RawEditorWorldFinish.cpp`를 `editor-world-finish.js`로 이식했다. C++ 기준은 `a9af29da799a51ce936892efba004b978b2c71ee`다. 원본 iterator의 cached 상한·현재 Pool/표 재조회·캡처 form 주소·Finder 소진·직접 쓰기와 반납 순서를 이 부모가 맡는다. 실제 Session의 Finder/Unpop/Release/Graph 연결은 EL-8b2d5에 남는다.

처음 capacity를 signed로 캐시하고 SID1의 실제 증가로 SID2부터 시작한다. free bit0 순회는 처음 상한을 유지하며 유효성 관문은 매 후보의 현재 Pool/현재 capacity를 사용한다. 다음 iterator를 먼저 진행한 뒤 캡처 form의 타입을 판정한다. noIsland만 Finder를 실행하며 좌표는 원문 float32→signed64 절삭 하위 DWORD→float32 반올림을 보존한다. island를 찾은 뒤에도 모든 후보의 Next를 끝까지 실행한다.

Finder 뒤에는 캡처 form의 두 현재 좌표를 boardSize getter보다 먼저 읽는다. 엄격한 열린 범위 안의 island만 남긴다. 삭제 좌표/표면 WORD 오프셋은 고정하되 가상 Unpop 뒤 spot 표, Release 뒤 표면 표는 현재 값을 다시 읽는다. 임시 SID와 Release SID는 각각 직전의 현재 Pool 주소로 재계산한다. 마지막 Graph(0)는 빈 Pool에서도 필수다.

## 검증

- 독립 `editor-world-finish-v2-x86.tsv` 원본618행 전부에서 완료/중단46건·현재7값·두 Pool 전체 raw BYTE·두 표면/두 spot 전체 Adler32·전체 효과 trace가 일치했다. 좌표 비정상/범위 밖, Pool/표 전환, capacity·타입·좌표 callback 변이와 중간 예외를 포함한다.
- 테스트 장치는 초기 입력5개만 받는다. 실제 typed array의 set을 Proxy로 관측해 쓰기 주소/폭/값을 얻고, 그 외 모든 BYTE의 보존도 비교한다. 기대 trace의 주소·셀을 실행이나 관측 위치 선택에 사용하지 않았다.
- 빈 Pool의 선택 장치/필수 Graph, 실제 Unpop 경계의 선행 표면 쓰기, 현재 Pool 주소 변경 뒤의 Release SID, 현재 spot/표면 전환과 고정 삭제 셀을 별도로 확인했다.
- 집중3/3,31.226초(`elecpj/out/e1539-focused.log`). Node22.23.5 집중3/3,40.966초(`e1539-node22-focused.log`). Electron 전체135/135, 실패/취소/미실행0,45.422초(`e1539-electron-tests.log`). Electron lint 통과(`e1539-lint.log`).
- 대응표210행 원천 대조와 호스트 경계 검사 통과(todo173·port15·adapt9·skip12·-1, 경계59파일/직접throw29곳). 최신 정기 전체는 E1538 Node26·E1536 Node22 각7,092/7,092다.

공유 웹 소스·번들 변경은 없다. 실제 게임/GUI를 실행하지 않았으며, 이 명시 장치 검사를 실제 편집 Session/게임 설치 완료로 세지 않는다. 완료 뒤 전체 회귀 주기는 v26=1/4(다음E1542)·v22=3/8(다음E1544)다.
