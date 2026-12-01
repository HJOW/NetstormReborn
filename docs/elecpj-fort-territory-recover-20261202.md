# Electron Territory 회복과 실제 저장소 — WB04-E1547

EL-8b2d5b의 기존 World 앞 지형 회복을 `elecpj/src/editor/fort-territory-recover.js`로 이식하고 실제 Session owner의 Runtime·Template·State에 연결했다. CPP 기준은 `a9af29da799a51ce936892efba004b978b2c71ee`의 `RawFortTerritoryRecover.cpp/.h`, Session 어댑터는 `c7cc50ab025acaf574988e8ebceebfaff79435ed`다.

공유 웹은 E588에서004bd600 writer만 옮겼다. 이번에는 웹에서 제외한004b5ec0 회복 부모를 Electron 전용으로 추가한다. 따라서210행 제외 전용 대응표에 중복 행을 만들지 않고 기존 웹 대응표의 공유 writer 행 메모에 Electron 연결을 기록했다. 웹의 분류·구현·base는 유지한다.

## 동작과 수명

지역120BYTE를 먼저0으로 만들고 현재 owner의 Territory를 읽는다. 20개의6BYTE 기록에서 두 번째BYTE의 mask4가 있는 경우에만29번 로그를 호출하며, callback 복귀 뒤 같은 현재BYTE에서 mask4를 지운다. 나머지BYTE/flags는 보존한다. 변경이 없어도 현재 owner를 다시 읽어 전체 기록을 쓰고, 쓰기 뒤 현재 owner의 State를 새로 빌려 첫BYTE의 mask4만 지운다. 앞선 State 뷰를 호출 사이에 장기주소로 보관하지 않는다.

Session 어댑터는 같은 Runtime의 `readTerritory`, 같은 owner의 기존 `writeTerritory`, 실제 `RawPlayerTemplateState.get`, 현재 `templateOwner`와 로그 장치를 사용한다. 별도 파일/Template·초기 owner 사본·State 사본을 만들지 않으며 World Load·loaded·Pool·난수를 진행시키지 않는다. 선택한 로그나 State 누락/물리 실패는 앞선 읽기·쓰기 효과를 보존한다.

## 검증

- 고정 `cpppj/tests/fixtures/fort-territory-recover-x86.tsv`의 **974행**(writer200·회복774) 전부에서 완료/중단510건·현재owner/여섯호출수·9헤더·두manager·세stream·세256BYTE출력·9State·원시입력/지역기록과 전체trace를 대조했다. 입력 열만으로 실행하고 출력 열은 결과 대조에만 쓴다. shared writer와 MemStream도 실제 제품 구현을 사용한다.
- fixture SHA-256: `120da4096de32e509054bae7b3f18495d5cf17f8cb0996dea0b94477fa181ff8`. 원본 fixture를 변경하지 않았다.
- 실제 Session owner를 생성자 순서로 조립하고 같은 Runtime/Template1·2를 사용했다. 로그 callback이 owner1→2로 바꾸면 slot1은 보존하고 slot2에 회복한slot1 기록을 쓰며 현재 slot2 State만251로 바뀐다. 이웃BYTE·Pool·난수·loaded는 그대로다. 반납 뒤 읽기는 실제 설치 모듈의 수명 관문에서 거부된다.
- 첫 실제 저장소 검사는 쓰기 전의 State 뷰를 장기주소처럼 읽어255를 관측해 실패했다. 현재 State를 다시 빌리면251이며 이전 버퍼와 달랐다. 시험을 동기 span 수명에 맞춰 교정했다. 원본974행은 최초에도 모두 통과했다.
- 최종 집중 Node26 **3/3**(4.653초, `elecpj/out/e1547-focused.log`), Node22 **3/3**(7.880초, `e1547-node22-focused.log`), Electron 전체 **150/150**·실패/취소/미실행0(27.209초, `e1547-electron-tests.log`)와 lint(`e1547-lint.log`)를 통과했다. 웹 대응표와 Electron 경계는 현행 인계에 최종 결과를 기록한다.

공유 웹 소스·번들은 변경하지 않았고 실제 게임/GUI를 실행하지 않았다. 전체 ExistingEditor 설치/실패·반납·제품 입력의 완료 판정은 후속이다.
