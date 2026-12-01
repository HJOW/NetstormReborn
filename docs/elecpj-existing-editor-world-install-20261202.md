# Electron 편집 모드·지연 Template 조립 — WB04-E1553

`makeExistingEditorWorldInstall()`은 공유 E1552의 `worldInstall` 장치에 넘기는 Electron 전용 정책이다. CPP `RawCampaignSession.cpp`의 독립 ExistingEditor 생성자/지연 Template/`MakeRuntime` 순서를 기준으로 삼았다(`c7cc50ab025acaf574988e8ebceebfaff79435ed`). EL-8b2d5b의 선행 조립이며 준비된 World 대여·전체 checkpoint·제품 GUI는 후속이다.

첫 파생 모듈/객체 전에 실제 World의 소유권·다리 연결·붕괴 모드를 fort=true/battle=false/challenge=false/editor=true로 설정한다. 같은 Player와 editor/missionPost/fullDeck, asset/regular/object/finish/reward/사제 재생 상태를 연결한다. 외부 Core 소유자가 있으면 같은 Player1 Core10BYTE를 선택한다. 로컬 로그인·이미 시작한 Runtime·중복/다른 owner 재사용은 거부한다.

Template 준비는 입력 Fort를 checkpoint까지 보유하며 기존 manager/header를 설치·삭제하지 않는다. 그 뒤 같은 Runtime.Objects에 E1551의 실제 일반 Fort child를 조립한다. 생성 성공을 loaded나 World 읽기 성공으로 세지 않는다. 실패하면 입력 Fort와 앞선 부분 효과를 보존하며 Client Player 대여를 정상 반납한다.

## 검증

실제 Client Core/Player/Template/World와 모든 첫 파생 모듈 생성자 구간을 사용했다. 모드 소비자·같은 Player1 Core 포인터, 기존4번 Template·전체 header·전체 Pool·난수 보존, 지연 입력·같은 Runtime/child, 반복/누락 장부 실패·반납 후 재대여를 확인했다. 최초 편집 검사에서 공통 진단 준비가 `assetState.inBattle`을 덮는 순서를 발견해 선행 E1552의 모드 훅을 진단 뒤로 옮겼다.

- Node26 편집2건/공유 설치11건 합계13/13(18.283초, `elecpj/out/e1553-focused-final.log`).
- Node22 편집2/2(19.651초, `e1553-node22-focused.log`).
- Electron 전체161/161(120.852초, 실패/취소/미실행0, `e1553-electron-tests.log`)·lint 통과(`e1553-lint.log`).

게임/GUI·AI 프레임을 실행하지 않았다. 원본/CD·기존 fixture는 변경하지 않았다. 제품 Edit 목록에서 여는 실제 편집 화면은 후속이다.
