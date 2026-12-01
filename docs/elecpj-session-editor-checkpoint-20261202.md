# Electron 실제 기존·신규 편집 checkpoint — WB04-E1560

`makeSessionEditorCheckpoint`는 기존 E1537 설치 부모를 같은 실제 외곽 Session/Template/Player와 E1543~E1559의 장치에 조립한다. CPP 기준은 `RawCampaignSession.cpp`의 `InstallExistingEditorCheckpoint`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)다. 실제 제품 Edit 명령/IPC·준비된 UI/후반 loaded/State 설치는 후속이며 이 단위를 창 진입 성공으로 세지 않는다.

파일 저장 연결을 이름 선택/Notify보다 먼저 설치한다. 지연 Fort와 UTF-8 경로로 같은 Template.LoadFile을 실행하고 실제 header valid·State/Notify·Subscriber/handle을 연결한다. 부재 파일은 실제 manager/신규자료/재읽기와 alternate1을 사용하며 손상 파일은 실제 readonly/clear/기본 이름 반복을 따른다. 정상 파일 뒤 현재 모드가 미션 요청이면 false로 돌아간다.

나머지는 같은 실제 World → Deck → 사제 준비 → 현재 camera/production → CoreWrite → 설치 범위의 실제 Fort snapshot → State bit0 제거/Notify → 시작 상태 검사 → 실제 편집 Player/WorldFinish 순서다. 정상 checkpoint만 ready를 표시하며 loaded는 false다. 예외에서 manager/State/파일/객체/RNG를 되돌리지 않고 동기 running guard만 반납한다. 재실행을 금지한다.

## 검증

단순 owner 계약을 넘어 실제 `RawCampaignSession` 외곽 생성자/현재 Session 게시, 같은 Client Player/Core/Subscriber/RNG와 실제 GameAssets·메뉴 Config·보호 파일 namespace를 사용했다. `originals/d/TEST01.fort`는 읽기만 해 시험 작업본에 설치했다. 기존 시험과 달리20Terr/Chaff를 비우지 않고 원본 전체 객체를 읽었다. 신전의 효과음은 외부 음향 경계에서 관측했고 발사기의 명령은 실제40칸 InputQueue로 예약했다. 처음 두 장치가 빠진 장면에서 중단됐고 올바른 postPop 음향 위치와 실제 큐를 연결해 해소했다.

6건의 집중 검사:

- 기존 전체 fort: 파일/World/Deck/snapshot/State/Player8·실제 큐/음향 요청·진행 저장·정상 반납/재대여와 재설치 금지.
- 부재 파일: 신규 manager/실제 초기자료·alternate1·빈 편집 World·kind2/등록ID·디스크 파일.
- 손상 작업본: 실제 파일 거부/삭제/clear/기본 이름 반복 뒤 신규 설치와 보호 원본 보존.
- Player 생성 직후 실패: 실제 파일/Player/State bit0/깊이1을 남기고 running만 닫으며 ready/loaded=false·재실행 금지와 재대여.
- 파일 뒤 미션 요청: 실제 파일/Subscriber 효과 뒤 false, World/checkpoint 미완료.
- startup 옵션1/실제 reader 누락: 이미 끝난 World/snapshot/파일 저장을 보존하고 명시 실패, 닫힌 snapshot 범위와 재대여.

성공 장면의 startup 옵션은 실제 Config의0 자연 관문이고 현재 Guide는 없는 상태다. 비영 옵션의 실제 SavedState reader·재접속/질문 UI와 활성 Guide/이름 선택 공급자는 후속으로 남긴다. 누락 장치를 상수0으로 채우지 않았다.

Node26 집중6/6(18.699초, `elecpj/out/e1560-focused-final.log`), 최종 재대여 검사까지 포함한 Node22 집중6/6(45.965초, `e1560-node22-focused.log`), Electron 전체178/178(76.299초, 실패/취소/미실행0, `e1560-electron-tests.log`)·lint 통과(`e1560-lint.log`).

공유 웹 제품 소스·기존 fixture·보호 원본/CD는 변경하지 않았고 실제 게임 창/AI 프레임을 실행하지 않았다. 같은 시기 Node22 정기 전체는 E1557 최종 공유 소스로7,098/7,098(1,065.200초)을 통과했고 E1556 Node26 정기는 그 뒤 순차 실행 중이다. E1560의 다음 정기 묶음도 이 실행 뒤에 순차 수행한다.
