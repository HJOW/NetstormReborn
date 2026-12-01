# Electron 기존 Fort 설치 외곽 — WB04-E1537

EL-8b2d를 공개 부모 경계로 나누고 첫 단위인 RawExistingEditorInstallOuter를 이식했다. 기준은 `e003de1a6853f98b49f2d7f2a6b3c418babd0e6b`의 `o/RawExistingEditorInstallOuter.cpp`다. `existing-editor-install-outer.js`가 기존 파일 설치·신규/손상 반복 분배·이름/미션 판정부터 편집 checkpoint까지를 담당한다. Player/WorldFinish·후처리·실제 Session 연결은 다음 하위 단위에 남긴다.

pending 이름을 먼저 빌린 뒤 current 이름과 비교하고, Guide 종료나 전체 이름 선택 뒤 현재 이름을 다시 읽는다. 빈/점 시작 이름은 기본 이름 부모를 한 번 선택한다. 존재 검사와 실제 읽기 직전의 경로는 별도 조회다. 파일이 유효하면 현재 manager 진단 후 State 첫 BYTE에만 bit0을 설정하고 현재 owner의 Notify·Subscriber·설정·제목을 순서대로 실행한다.

손상 파일은 고정 owner 헤더의 +8 저장 억제 DWORD를1로 쓰고 같은 owner를 반납한다. 반납 뒤에는 현재 owner 헤더에0을 쓰며 로그·현재 기본 이름 판정·현재 경로 삭제·전체 기본 이름 선택 뒤 존재 검사부터 반복한다. E1531의 실제 신규 파일 분배 부모를 재사용하며 임의 재시도 상한이나 빈 성공은 추가하지 않았다. 각 하위 예외는 앞선 쓰기를 보존한다.

파일 설치 뒤 현재 미션 모드가 비영이면 미션 요청만 실행하고 false로 반환한다. 편집 분기는 World→Deck→사제→카메라→생산→Core 쓰기→snapshot→현재 State bit0 제거→현재 Notify→startup→현재 Editor 판정/설정/Player 순서다. 반환 true는 이 checkpoint까지이며 전체 State 완료/loaded나 UI 공개를 뜻하지 않는다.

## 검증

- `existing-editor-install-outer-x86.tsv` 원본258건 중 이 부모의 선택 범위148건을 대조했다. 완료/중단점·현재8필드·9헤더/9State/세 이름의 전체 물리 BYTE·설정·전체 trace 일치. 초기 poll/cleanup 또는 startup 비영 본문110건은 C++ 검사와 같은 기준으로 제외했다. 원본 도구의 잘못된 `INSTALL:alternate-before` 부가 계측도 C++와 같이 명시 제외했다.
- `editor-default-name-x86.tsv` 원본252건 전부에서 현재 이름·Guide/미션 판정·선택 callback 변이·설정 기본 이름의 호출 순서가 일치했다. 두 fixture의 기대 출력은 실행 입력으로 사용하지 않았다.
- 필수 startup 누락 시 이미 변경한 State/통지를 보존하고, 미션 요청 뒤 World를 호출하지 않음을 확인했다. 손상→부재 신규→유효 파일 및 반납 예외에서 고정 owner/변경된 owner·현재 삭제 경로·alternate 공개 순서를 확인했다. 실제 Session/월드 하위는 이 검사에서 명시 장치이며 실행 완료로 세지 않았다.
- Electron 전체129/129, 실패/취소/미실행0,33.593초(`elecpj/out/e1537-electron-tests.log`). Node22.23.5 집중4/4,2.465초(`e1537-node22-focused.log`).
- Electron 최종 lint·대응표210행 원천 대조·호스트 경계 검사 통과(`e1537-lint-final.log`). todo175·port13이며 경계59파일/직접throw29곳은 같다.
- 공유 웹 소스·번들 변경 없음. 최신 정기 전체는 E1534 Node26·E1536 Node22 각7,092/7,092다. 완료 뒤 주기는 v26=3/4(다음E1538)·v22=1/8(다음E1544)다.
