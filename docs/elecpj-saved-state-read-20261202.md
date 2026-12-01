# Electron 저장 상태 읽기 부모 — WB04-E1562

`readSavedState`는 cpppj `o/RawSavedStateRead.cpp`(`d207940cd190bbf84cba9e7d024e84b137aad5dd`)의 원본004b5890 부모를 옮긴다. 편집 checkpoint의 기본 startup 옵션과 LAN 복구가 공유하는 선행 장치다. 실제 Client 전역·사용자 `Saves/!state.dat`·재접속 UI는 후속이다.

원문 경로 존재 관문은 scratch/Player/미선택 장치를 건드리지 않는다. 존재하면 파일 object의 마지막 두 DWORD만 먼저0으로 쓰고 파일을 연다. 서명·점 포함 이름 검사를 거친 뒤 pending, restore owner, 저장 시각과8개 Player 레코드를 순서대로 읽는다. Player base는 레코드의 일곱 read 뒤 다시 조회한다. 이전 handle·subscriber와 현재 Player, Core 메타데이터는 선택 위치에서만 바뀐다. 메타데이터 callback 뒤 지역 flags를 다시 읽고 참가자 수를 센다.

부분 읽기의 반환 길이를 새 실패나0 패딩으로 바꾸지 않는다. 같은 명시 scratch와 출력 DWORD/Player의 남은 BYTE를 사용한다. 세 꼬리 전역을 직접 읽은 뒤 종료 DWORD가0이고 참가자2명 이상일 때만 signed 저장 시각을 반환한다. 정상/조기 반환과 예외는 같은 파일을 한 번 반납하며, close 실패에서도 이중 반납하지 않는다. 물리 밖/NUL 없는 입력은 앞선 부분 효과를 보존하고 명시 실패한다.

## 검증

기존 원본 `saved-state-read-x86.tsv`를 수정하지 않고 읽었다. LF 정규화 SHA-256은 `f08cdcc2b456c2a835dcd7aca7f8afb0ddace2ed70bdb7be2bdb4008b83b85a2`다. 총542관측 중 호스트 물리 밖4건은 원본 분석 자료로 구분하고 정상 성공으로 세지 않는다. 나머지538건은 입력/외부 응답만 재현한 뒤 원본의 반환값·현재 전역·두 Player 전체·이전 이름256BYTE·메타데이터144BYTE·scratch392BYTE·전체 trace를 대조했다. 선택 중단32건과 예외 반납24건도 일치한다.

집중3건은 위538관측, 부재/누락 장치의 선택 위치와 한 번 반납, 물리 밖 Player/NUL 실패의 부분 출력을 확인한다. 실제 파일·Client 통합 검사를 대신하지 않는다. 공유 웹 소스·기존 fixture·보호 원본/CD는 변경하지 않았으며 실제 게임 창/프레임을 실행하지 않았다.

Node26 집중3/3(0.808초, `elecpj/out/e1562-focused.log`), Node22 집중3/3(1.735초, `e1562-node22-focused.log`), Electron 전체185/185(95.585초, 실패/취소/미실행0, `e1562-electron-tests.log`)와 lint 통과(`e1562-lint.log`). 대응표210행은 원천과 일치하며 port21·todo167이다. 같은 시기 E1560 웹 Node26 전체7,098/7,098(688.679초)이 완료됐고 Node22가 뒤이어 순차 실행 중이다.
