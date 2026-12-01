# Electron 기존 편집 월드·Deck 연결 — WB04-E1554

`makeExistingEditorWorldLoad`는 같은 실제 Session에서 Building/Motion을 연결하고 Runtime의 일반 Fort 읽기를 호출한다. CPP 기준은 `RawCampaignSession.cpp`의 `LoadExistingEditorWorld`·`LoadExistingEditorDeck`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)이다. EL-8b2d5b의 World/Deck 단계이며 전체 checkpoint/GUI·loaded 완료는 후속이다.

모드·조립·같은 실제 Pool/Runtime과 한 번 진입을 검사한 뒤 시작 표식을 먼저 쓴다. Runtime은 BeginLoad/깊이1 뒤 실제 Player 생성 → 현재 CoreData 읽기(편집/post 자연 반환) → Territory 회복 → 일반 Fort의 지형·Objects/Money/Badges/Technology → Graph/깊이0 순서로 실행한다. World 성공 뒤에만 별도 ready를 표시한다. Deck은 이 이후 부모가 고정한 슬롯으로 읽으며 loaded를 켜지 않는다.

## 검증

보호 `originals/d/TEST01.fort`는 읽기만 했고 각 시험의 새 실제 Template에 설치했다. 실제 지형과 빈20Terr/Chaff·기술 목록으로 일반 월드를 구성했다. 다른 Pool을 거부하며, 전체 편집 대상의 cpppj 교차 열기/전체 객체 보존은 후속EL-8c2에 남긴다.

실제 Player 기술 부모 생성·지형/Graph와 rank UI1회·깊이0·변환표 반납을 확인했다. 그 뒤 같은 실제 FullDeck/생산 부모와 게임 난수로 Deck을 읽었다. World 이전 Deck과9번 슬롯을 거부했다. Player 생성 직후 callback이 실패하면 실제 기술 부모·깊이1·시작 표식을 보존하고 ready/loaded는 false이며 재설치는 거부한다. Runtime 전체 실패 깊이를 임의0으로 되돌리지 않았다.

처음 검사 장면은 전체 Session 생성자의 Outcome/AI 모듈 후반 조립을 빠뜨려 Building 준비 관문에서 중단됐다. 같은 실제 생성자 순서를 추가했고 AI 프레임은 실행하지 않았다.

- 집중2/2(10.013초, `elecpj/out/e1554-focused.log`), 실제 Deck 추가 후 Node22 집중2/2(36.138초, `e1554-node22-focused.log`).
- 다른 Pool 거부까지 포함한 최종 Electron 전체163/163(63.621초, 실패/취소/미실행0, `e1554-electron-tests-final.log`)·lint 통과(`e1554-lint-final.log`).

게임/GUI를 실행하지 않았다. 원본/CD·기존 fixture·공유 웹 제품 소스는 바꾸지 않았다. 다음은 같은 Session의 신규자료와 checkpoint/snapshot 설치 scope다.
