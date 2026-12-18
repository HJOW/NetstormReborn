# CP1480 / CP-MPCANCEL-2 실제 복귀 검증 완료

2026-12-18 HJOW-Athlon. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 수정·재디컴파일은 없다. [CP1479 수정과 집중 검사](cpp-multiplayer-cancel-1479-20261218.md)를 바탕으로 해당 호스트의 실행 확인 예외를 적용하고 사용자 데이터를 `extracted/cp1480` 아래로 격리했다.

영어와 한국어 실제 창 각각에서 메인 메뉴 → Multiplayer → 최상위 Cancel → 메인 메뉴를 세 차례 반복했다. 매회 Campaign과 Options 버튼·Multiplayer 재진입을 확인했고 ESC 우회 없이 Cancel 한 번으로 복귀했다. 이름·서버 주소·프로필 선택창의 개별 취소, 저장된 프로필 이름 보존 및 취소한 주소 미저장, Connect → 로컬 host 대기실 → 대기실 Cancel → 옵션 Cancel → 메인 메뉴도 각 언어에서 확인했다. 두 프로세스 모두 정상 종료0이다. 원시 보고·화면·입력은 `extracted/cp1480/final-en`·`final-ko`에 있다. 다른 PC 참가자 간 접속은 이번 검사 범위가 아니다.

기존 집중 검사는 CP1479의 메뉴179/179·수송30/30·엔딩/Guide17/17, 총226/226이다. 새 제품 빌드는 없으며 EXE SHA-256은 `772907fac5b8c6305863f253a2c2f00c50cb17ff4837217ad638e2f8d5cb1a2a`다. AGENTS.md·originals·originalCD·기존 fixture 2,816파일의 이름/해시는 기존 기준과 동일하고 사용자 실제 저장소도 불변이다.

검증 도구는 Native Options의 `raw_menu_item`을 검사하도록 고쳤다. 첫 재시도 `retry-en`은 세 순환과 대기실까지 마친 뒤 명령줄 임시 주소가 options.cfg에 저장돼야 한다는 잘못된 기대값에서 실패했다. 임시 주소는 저장되지 않을 수 있으므로 취소한 새 주소가 저장되지 않는지 검사하도록 수정했고 해당 실패 실행은 정상 종료 검증에 포함하지 않았다. 도구 실행: `python tools/testing/cpp-multiplayer-cancel-check.py --output extracted/<새 경로> [--language korean]`. DN/EL 후속은 각 인계 문서의 미완료 상태를 유지한다.
