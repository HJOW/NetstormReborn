# Electron 시작 상태 검사 부모 — WB04-E1559

편집 checkpoint 뒤의 `CheckStartupState` 부모를 `startup-state-check.js`로 이식했다. CPP 기준은 `RawStartupStateCheck.cpp`의 `2ede402738f34e759293df90663c01f4efdd5604`다. 실제 저장상태 reader·파일/이름/Core 복원·재접속 UI는 별도 하위이며 이 단위가 구현했다고 세지 않는다.

옵션0에서만 나머지 장치를 생략한다. 비영이면 saved signedDWORD와 현재 double 벽시각을 읽고 double 차이·분 변환 뒤 float32로 저장한다. saved0도 시각 조회 뒤에 판정한다. 0분 초과/45분 미만의 엄격 관문에서 Yes/No 번역 → 버튼 서식 → 질문 번역 → float32분의 double 인자를 포함한 서식 → Tell(text,0,0) 순서다. 하위 예외는 reader의 pending 등 앞선 효과와 함께 전파한다.

## 검증

기존 원본 fixture `startup-state-check-x86.tsv`의 **두 x87 정밀도390관측 전체**에서 정상 반환·선택 중단·현재 pending·모든 callback 순서·서식의 double 메모리 인자가 일치했다. 중단 때 EAX는 호스트 ABI 차이로 비교하지 않는 기존 CPP 시험과 같은 기준을 사용했다. 분/관문 알고리즘을 시험에 복제하지 않았다.

fixture의 체크아웃 CRLF 원문 해시는 `6c342db72c8f55fb934f5bbcceec253305b5c448418849a3fd2edf357f22edbe`, LF 정규화 해시는 `3c1f3cd6718c3db2f8a0eea3d8c9a560b68e21d6f5362f95100290d9856768ea`다. 최초 시험은 LF 정규화한 자료에 CRLF 해시를 대조해 실패했고 해시 기준만 정규화 해시로 고쳤다. 원본 fixture는 변경하지 않았다.

- Node26 집중2/2·원본390행(0.228초, `elecpj/out/e1559-focused.log`), Node22 집중2/2(0.644초, `e1559-node22-focused.log`).
- Electron 전체172/172(52.797초, 실패/취소/미실행0, `e1559-electron-tests.log`)·lint 통과(`e1559-lint.log`). 대응표210행은 todo168·port20·partial0·adapt9·skip12·-1로 원천과 일치한다.

공유 웹 제품 소스·보호 원본/CD·기존 fixture를 변경하지 않았고 게임/GUI를 실행하지 않았다. 다음은 전체 기존/신규 편집 checkpoint의 실제 장치 조립이다. 비영 옵션의 실제 SavedState 읽기·재접속과 LAN 복구는 후속으로 남는다.
