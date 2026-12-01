# Electron Session State 통지·파일 저장 연결 — WB04-E1558

`bindSessionFortFileSave`는 같은 실제 Session의 `RawPlayerTemplateState.changed`를 E1535의 실제 Template 이미지/파일 저장 부모에 연결한다. CPP 기준은 `RawCampaignSession.cpp`의 `BindFortFileSave`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)다. 전체 checkpoint에서 이름 선택/State 통지보다 먼저 빌릴 선행 장치이며 연결 자체로 저장하지 않는다.

Notify가 선택한 슬롯의 같은 실제 manager/35섹션을 직렬화한다. 이미지 뒤에 현재 readOnlyForts DWORD와 battleOwner·같은 hiddenPlayers를 읽으며 선택 슬롯을 로컬 owner로 치환하지 않는다. 현재 TYPE 개수와 실제 이미지 진단을 공급하고 보호 writer만 빌린다. 렌더러에 Node 파일 API는 추가하지 않았다.

## 검증

실제 편집 모드의 Session과 보호 파일 namespace를 사용했다. 원본은 읽기만 해 시험의 새 보호 사본/한글 작업 경로를 만들었다. 같은 실제 State의 Notify가 State12=77을 디스크에 저장하고 기존 끝BYTE91/92/93과 보호 원본을 보존했다. writer 실패에서 메모리88/디스크77을 유지했고 다시 연결한 실제 writer가88을 저장했다. loaded/Runtime은 앞당기지 않았다.

readOnly와 현재 localOwner2의 hidden 관문은 이미지 마지막 선택 `Terr19` 뒤에 읽혔고, 억제 시 파일 장치가 없어도 성공했다. 억제를 해제했을 때만 누락 파일 장치에서 실패했다. 슬롯1을 저장하면서도 로컬 owner2 정책을 읽었다.

- Node26 집중2/2(7.830초, `elecpj/out/e1558-focused.log`).
- Node22 집중2/2(19.888초, `e1558-node22-focused.log`).
- Electron 전체170/170(91.448초, 실패/취소/미실행0, `e1558-electron-tests.log`)·lint 통과(`e1558-lint.log`).

실제 게임/GUI를 실행하지 않았고 공유 웹 소스·기존 fixture·보호 원본/CD는 변경하지 않았다. 다음은 시작 상태 검사 부모와 전체 checkpoint/신규 외곽 조립이다.
