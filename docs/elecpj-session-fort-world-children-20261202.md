# Electron 기존 Fort 월드 하위 연결 — WB04-E1551

`session-fort-world-children.js`는 CPP `RawCampaignSession.cpp`의 `MakeExistingFortChildren`(기준 `c7cc50ab025acaf574988e8ebceebfaff79435ed`)을 같은 실제 Session에 연결한다. 기존 웹 `RawFortMoneyLoad`·`RawFortMetaLoad`·원시 Objects/Contents reader를 재사용했다. EL-8b2d5b의 선행 부품이며 제품 편집 Session/GUI는 아직 연결하지 않았다.

Objects는 같은 Runtime의 로더·Template·현재 변환표를 쓴다. Money는 선택 시점의 현재 header/savedGame/known/difficulty와 같은 분산 SP·게임 난수·깊이를 빌리고 원문 정책이 저장 금액을 소비한다. Badges는 실제 Client6160BYTE 장부에 쓴다. Technology는 기술 부모 뒤에 선택한 반환 stream을 보관해 TypeNames가 current를 바꿔도 같은 노드를 읽는다. 원시 Contents가 즉시 실제 Form6을 만들며 반환 false를 완료 오류로 바꾸지 않는다. 정상 꼬리만 현재 변환표를 해제하고 rank UI를 부른다.

## 검증

- 실제 owner/Runtime.Objects의20Terr·Chaff, 같은 Client 장부, 같은 분산 SP와 기술 그릇에 연결했다. TypeNames 선택 뒤 current가 달라도 캡처 Technology의 pos3과 실제 TYPE75 Form6·flags0x20을 확인했다.
- Money의 fort194162와 battle 난이도1의6500, 제외 Player flags0x20, 현재 savedGame에서 추가 난수/표시 없음, manager 진단 실패 뒤 깊이0을 확인했다.
- 기술 두 번째 생성 장치가 실패하면 첫 실제 생성·pos5·변환표를 보존하고 깊이만0으로 복구했다. UI/loaded는 앞당기지 않았다. 다른 Pool과 누락 Template도 거부한다.
- 최초 집중 검사에서 장면의 기본 battle 모드와 장부 TYPE75의 실제 인덱스11을 잘못 가정했다. 시험 입력/관측 위치를 고쳤다. 짧은 논리 stream은 실제 여유 물리가 있어 즉시 실패하지 않으므로 실패 검사는 두 번째 생성 callback을 명시적으로 중단한다. 제품 로더의 물리/논리 계약을 바꾸지 않았다.
- Node22 집중3/3(6.613초, `elecpj/out/e1551-node22-focused.log`), Electron 전체159/159(30.691초, 실패/취소/미실행0, `e1551-electron-tests.log`), lint 통과(`e1551-lint.log`).

공유 웹 제품 소스·번들·기존 fixture·보호 원본/CD는 변경하지 않았다. 게임/GUI를 실행하지 않았다. 다음은 지연 Template와 일반 Runtime을 조립하는 공유 설치 확장 경계이며, 전체 checkpoint/신규자료·입력 공개는 후속이다.
