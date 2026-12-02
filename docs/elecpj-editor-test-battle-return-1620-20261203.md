# Test Battle의 실제 편집 복귀(E1620)

## 연결 범위

실제 테스트 미션의 Game 메뉴에 cpppj `RawGameMenus::Game`과 같은 Return to Editing(0x020000c2, y=1)을 추가했다. 그 뒤 Review/Restart/Leave와 호스트 Quit 행은 원래 순서로 둔다. View/Options/Players는 기존 공유 부모를 사용한다. 일반 웹 메뉴는 바꾸지 않았다.

E1570의 복귀 부모가 같은 Guide를 해제하고 현재 Fort 이름을 pending에 복사한 뒤 선택 모드2/다음 State1을 예약한다. Battle/phase14에서는 같은 사용자 작업 파일을 다시 읽고 State 비트/게임 시각을 원문 순서로 갱신한다. 검사나 파일 오류보다 next1 기록이 먼저 남도록 장치를 첫 선택 하위에서 지연 검증한다. 다음 Poll의 기존 Native Fort 준비가 전투 이탈/정리·새 편집 전송·World·checkpoint·UI와 State4 공개를 맡는다.

`editor-battle-return.js`는 실제 Template/Session/보호 파일 장치만 빌린다. 현재 섬 count/존재/owner는 같은 raw 목록 뷰를 기존 `RawIslandQueries`에 제공한다. 소유 섬이0개인 Notify 분기도 같은 `RawPlayerTemplateState.changed`의 manager/isMine/mission/preventSave 관문과 기존 `saveTemplateFile`에 연결했다. 별도 지형/Player/Template 사본은 만들지 않는다. 이0개 분기의 실제 게임 재현을 이번 두 창 검사에 포함한 것은 아니다.

## 실제 왕복 검사

HJOW-Athlon의 격리 UserData에서 실제 메뉴/키보드/마우스로 다음 두 왕복을 확인했다. 인위적인 승패/완료/위치 주입은 하지 않았다.

| 입력 맵 | 실제 흐름 | 보존 결과 |
| --- | --- | --- |
| TEST01 | 목록 → Test Battle → Go! → 자연90프레임 → Return to Editing → Save as `ReturnedTestCopy` → 메인 메뉴 No → 목록 재열기 | 저장 표현 자산7,267개의 TYPE/owner/좌표 일치·복귀 시 English 바이트 불변 |
| English 없는 신규 `LiveTestFresh` | 새 맵/기본 English 자동 생성 → 실제 후보 섬 배치 → Test Battle → Go! → 자연90프레임 → Return to Editing → Save as `ReturnedFreshCopy` → 메인 메뉴 No → 재열기 | 저장 표현 자산1,485개의 TYPE/owner/좌표 일치·복귀 시 English 바이트 불변 |

저장 표현 비교는 기존 E1617과 같이 raw+40의 `&9` 제외/F32 좌표의 signed 정수 절삭을 적용한다. 원시 runtime 전체의 순간 상태나 픽셀 동일 판정이 아니다. 전투 World와 복귀 Editor World가 다르고 Guide가 해제됐으며 편집 World가 State4/loaded/HUD 정상임도 확인했다.

두 경우 모두 페이지/console 오류0·외부 HTTP(S) 요청0이다. 포획/희생·특정 적 공격·승리 재현은 하지 않았다. 보고서는 `elecpj/out/e1620-live-return/report.json`과 `e1620-live-new-return/report.json`이며 같은 폴더의 복귀/저장 재열기 스크린샷을 확인했다.

## 회귀 검사

실제 앱/보호 파일 집중1/1(62.082초)은 실제 시계 캡처·로컬 패킷/상태 접속과 공통 Ready UI 준비를 거친 Battle Session에서 Fort 재읽기·Guide 반납·next1·새 Editor/State4·English 보존을 확인했다. 접속 준비 중 실패가 미설치 커서 정리 오류에 가려지지 않도록 시험 종료 경로도 정리했다. Native 완료 플래그를 쓰지 않았다.

lint·대응표210행(todo149/port36/partial3)·경계57파일/직접throw29곳·15파일과 제품/호스트 빌드(64.943초/10.274초)가 통과했다. Electron 번들은6,160,490바이트(Git 제외)이며 공유 웹 번들은5,916,017바이트 그대로다. Electron 전체377/377(524.979초, `elecpj/out/e1620-tests-full.log`)과 E1620 정기 웹 Node26.13.0 전체7,135/7,135(1,269.899초, `elecpj/out/e1620-web-tests-full-node26.log`)도 통과했다. 두 경우 실패·취소·미실행0이다. Node22 최신은 E1616의7,135/7,135(1,642.571초)이며 다음 정기 주기는 E1624의 Node26→Node22다.

이 단위로 편집 Test Battle 진입(E1619)과 복귀의 EL-8d를 마감하며, 다음은 EL-8e1 시나리오 모델이다. 상태 정리 saveBattle/Native descend와 LAN 의존분 전체를 완료한 뜻은 아니다. 원본/CD·AGENTS.md·README 개요는 수정하지 않으며 다른 작업의 dotnetpj 변경은 stage하지 않는다.
