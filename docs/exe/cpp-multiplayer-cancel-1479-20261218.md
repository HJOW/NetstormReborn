# CP1479 / CP-MPCANCEL-1 수정·CP1480 검증 중단 인계

2026-12-18 작업/마지막 디컴파일 PC HJOW-Athlon. 원문 수정·재디컴파일 없음. 사용자가 목표를 해제하여 검증을 중단했다. 엔딩 CP-END-1~3은 CP1476~1478에서 완료했고, 멀티플레이어 취소 복귀 구현 CP-MPCANCEL-1은 완료했으며 반복/대기실 검증 CP-MPCANCEL-2는 미완료다.

## 원인과 수정

수정 전 실제 창에서 Multiplayer → 이름 입력 → 옵션 Cancel을 눌렀을 때 current_dialog만0으로 바뀌고 page=mission·raw_session·월드 대여1이 남는 것을 재현했다(종료0). `UberEditor.inc`의 최상위 Cancel이 Tell(BLANK)를 예약해 선택 창만 없애던 원인이다.

최상위 Cancel은 기존 `LeaveBattle(2,2)`를 일반 입력 큐에 예약하고 현재 옵션 token을0으로 만든다. 선택 callback 안에서 World를 직접 파괴하지 않는다. 기존 Gump Kill/후반 Cleanup·Native State3의 전투 이탈·UI/Session 대여 정리·메인 버튼 생성 경로를 사용한다. 프로필/설정 초기화는 추가하지 않았다. 하위 이름·주소·프로필 목록의 취소와 연결 후 LAN 대기실의 Connect(6) 취소는 변경하지 않았다.

Release 제품/R·세 집중 대상 빌드 종료0. 기존 메뉴/체크포인트179/179, 실제 로컬 수송/전투 이탈30/30, 엔딩/Guide/이탈/승패17/17로 **226/226, 실패0**이다. 수정 후 영어/한국어 실제 창에서 첫 최상위 Cancel은 메인 메뉴로 복귀하고 월드·대여가0이 됐다. 이어 Campaign 버튼과 Back, Options 버튼도 실제로 동작했다. 이름/주소/프로필 목록의 첫 개별 취소도 통과했다.

## CP-MPCANCEL-2 재개 위치

준비한 `tools/testing/cpp-multiplayer-cancel-check.py`는 영어/한국어 각각 첫 순환의 Options 검증에서 멈췄다. 도구는 옛 호스트 `popup=options`를 기대했으나 실제10.78 제품은 `page=main`, 빈 popup, `raw_menu_item`에 Resolution/Language 등이 있는 Native 메뉴다. **Options 클릭 실패나 제품 복귀 실패가 아니라 검증 도구의 기대값 오류**다. 제품 수정 없이 해당 assertion을 실제 raw 메뉴 기준으로 바꾼 뒤 이어 검증한다.

명령: `python tools/testing/cpp-multiplayer-cancel-check.py --output extracted/<새 경로> [--language korean]` (저장소 루트). 게임 창이 뜨므로 예외 호스트/명시 확인 규칙과 격리 사용자 루트를 유지한다. 도구는 세 번 왕복, 프로필 이름/주소 보존, Campaign/Options 재진입, Connect → 로컬 host 대기실 → 대기실 Cancel → 최상위 Cancel → 메뉴와 정상 종료를 검사하도록 준비했으나, **세 번 반복·LAN 대기실 검증과 최종 정상 종료는 아직 실행되지 않았다**. 실패 finally가 자기 프로세스를 종료했으므로 두 실패 실행을 정상 종료로 세지 않는다. 실행 중인 이번 작업 게임/도구 프로세스는 없다.

원시 자료: `extracted/cp1479/before`는 수정 전 재현, `extracted/cp1479/build.log`·`popup-tests.log`·`transport-tests.log`·`ending-tests.log`는 빌드/집중 검사, `extracted/cp1480/english`·`korean`은 수정 후 첫 순환과 도구 실패 보고/PNG다. 다음 새 단위는 **1480**이며 이 검증을 계속하면 된다. DN-MPCANCEL-01·02와 EL-9-66·67은 기존 인계의 미완료 후속으로 유지한다. 다른 판본 구현은 하지 않았다.

CP1478 일반 중단 회귀 도구의 --check-saved-state-delete가 assets/game-data/d/!state.dat에 만든 신규36바이트 sentinel은 내용/작성 경로를 확인하고 `extracted/cp1478/ordinary-abort/install-state-sentinel.dat`로 이동해 시험 부산물을 정리했다. originals/originalCD 파일은 건드리지 않았다. 새 ZIP 없음.

최종 제품1479 Netstorm.exe SHA-256: `772907fac5b8c6305863f253a2c2f00c50cb17ff4837217ad638e2f8d5cb1a2a`.
