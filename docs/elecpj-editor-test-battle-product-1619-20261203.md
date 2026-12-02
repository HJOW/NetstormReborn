# 실제 편집 Test Battle 진입(E1619)

## 연결 범위

EL-8d1의 실제 Game → Test Battle을 활성화했다. E1570에서 원본174관측으로 대조한 `dispatchEditorTestBattle`을 같은 앱의 Fort snapshot·ClientCampaignGuide·사용자 시나리오 파일에 연결했다. 현재 manager 관문 뒤 같은 Battle/Fort snapshot을 수행하고, English sidecar를 보장한 뒤 Guide를 생성하며 공장 정상 복귀 뒤 mode64=1을 쓴다. sidecar 준비 실패만 Guide 생성 전 경고로 바꾸고 snapshot/Guide/State 실패는 상위 진단에 남긴다.

Guide의 First는 단계0 표식을 쓰고 다음 프레임에 Init한다. 그동안 이전 Editor World는 유지하며 입력을 보류한다. 처음 실제 검사에서는 이 두 프레임에 이전 편집 입력이 아직 준비되지 않은 새 Tutorial 장치를 요구해 오류가 났다. 공유 웹의 수명 검사는 그대로 유지하고 Electron 입력 부모에서 전환 구간만 보류하도록 수정했다.

Init의 다음7 요청은 같은 `runCampaignRequestFrame`에서 소비한다. 기존 Editor가 있으므로 Electron 어댑터가 원래 `runCampaignMissionStarting`의 capture → 전체 State 정리 → 음악/자기 정지 → 새 Campaign World → State8 로컬 접속 순서를 실행한다. 조회용 임시 World·완료 플래그 주입·기존 월드 조기 반납은 사용하지 않는다. 새 Tutorial/Start/HUD와 이후 미션 프레임은 기존 공유 앱이 준비한다.

Script·별칭 Fort·재시작은 같은 보호 작업본 namespace와 현재 언어→English 대체 reader를 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 편집 복귀는 별도 EL-8d2의 다음 단위다.

## 실제 창 검사

실행 확인 예외 호스트 HJOW-Athlon에서 새 격리 UserData를 사용했다. 실제 메뉴/키보드/마우스로 다음 두 경우를 검사했다.

| 경우 | 실제 입력과 결과 |
| --- | --- |
| TEST01 | 실제 목록 → Game/Test Battle → 새 World/phase14 → 브리핑 Go! → 자연90프레임. Guide mode1·sequence4·초기 자본/실제 SP 각각50,000·HUD 연결 정상 |
| English 없는 새 맵 | 파일 부재 확인 → Create New Map의 `LiveTestFresh` → 기본 English 자동 생성 → 실제 후보 섬1개 배치/Done → Test Battle → 브리핑 Go! → 자연90프레임. mode1·sequence4·초기 자본/실제 SP 각각5,000·HUD 정상 |

두 경우 모두 페이지/console 오류0·외부 HTTP(S) 요청0, 렌더러의 process/require는 undefined다. 새 전투 World가 이전 편집 World와 다름도 확인했다. 포획/희생·특정 적 공격·승리 재현은 하지 않았다. 새 맵은 건설용 사제가 있는 섬을 실제 배치했으며 승패/진행 상태를 주입하지 않았다.

보고서는 `elecpj/out/e1619-live-test-battle-final/report.json`과 `e1619-live-test-battle-new-final/report.json`이다. 각각 브리핑/게임 시작 스크린샷을 남겼고 새 맵 시작 화면을 확인했다. 첫 신규 검사의15초 버튼 대기는 첫 목록 이관 중 만료됐으므로 목록 게시를 기다린 뒤 Create New Map을 찾도록 검사 도구를 수정했다. 게임의 이관/목록 동작은 바꾸지 않았다.

## 회귀 검사

집중 제품 검사는 실제 보호 파일/앱/Guide로 뗌·snapshot·First/Init 두 프레임·입력 보류·다음 State7에서만 World 교체·State8 접속을 확인했다. 기존 전체376/376(370.391초)이 통과했고 입력 보류 수정 후 집중1/1(46.022초)·최종 실제 두 창 검사를 통과했다. 최종 소스/번들 기준 전체376/376(439.952초, `elecpj/out/e1619-tests-final.log`)도 통과했다. 실패·취소·미실행0이다.

최종 lint·대응표210행(todo149/port36/partial3)·경계57파일/직접throw29곳·15파일이 통과했다. 최종 제품/호스트 빌드는53.436초/8.191초이며 Electron 번들은6,156,957바이트(Git 제외)다. 웹 번들은5,916,017바이트 그대로다. 정기 웹 Node26/22는 E1616에서 각각7,135/7,135 통과했고 다음 정기 Node26 주기는 E1620이다.

원본/CD·AGENTS.md·README 개요는 수정하지 않았고 다른 작업의 dotnetpj 변경은 stage하지 않는다. push하지 않는다.
