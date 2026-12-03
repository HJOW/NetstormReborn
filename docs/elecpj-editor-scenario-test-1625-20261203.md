# 시나리오 편집 값의 Test Battle 반영(E1625, EL-8e4)

## 연결과 실패 정책

cpppj `UberScenario.inc`의 `PrepareScenarioTest`(`68a9545e25b148e5d4910fe532c9ec4009be8702`)를 같은 앱/World의 Scenario owner에 연결했다. 원문 순서대로 현재 맵 snapshot 후 같은 맵의 dirty controller만 `save(false)`로 저장하고 English 파일을 보장한 뒤 새 Guide를 만든다. 명시 삭제된 시나리오는 자동 복구하지 않고 동시 변경/삭제 충돌도 기존 보류 문서를 유지한다. 저장 실패는 Guide 생성 전에 경고로 전달하며 이전 World/모달·다음 State를 유지한다. snapshot 자체나 Guide 생성 실패는 기존 상위 진단에 남긴다.

Scenario UI가 없거나 변경이 없으면 기존 파일 선택/기본 English 생성 경로를 그대로 사용한다. Guide의 First/Init·State7/8·미션 시작은 E1619의 기존 부모이며 새 시작 상태나 기술/AI 복사본을 합성하지 않는다. 공유 웹 소스와 번들은 변경하지 않았다.

## 실제 창 검사

HJOW-Athlon의 실행 확인 예외를 적용해 별도 UserData로 실제 Electron을 실행했다. `smoke-editor-scenario.mjs`는 실제 메뉴/마우스/문자 입력으로 TEST01의 SP9876·로컬 기술 `sunWalker;windBattery`·한글 AI 이름·AI 자본3210·AI 기술·행동 간격99·동맹1/3·한글 브리핑을 편집·저장·재열기한다. 같은 입력을 CPP 컨트롤러에 전달한 저장 파일과 전체 바이트가 일치했다(SHA-256 `06be0bab567ca261f39d6bee1be7975478b309b59171a6e3f66e94541f274651`).

실제 Game ▸ Test Battle로 새 World를 설치하고 Go! 뒤 다음을 관측했다.

| 항목 | 실제 시작 상태 |
| --- | --- |
| 로컬 SP | 설정/실제 Session 모두9876 |
| 로컬 기술 | sunWalker·windBattery 있음, sunCannon 없음 |
| AI | 실제 brain 존재·이름 표시BYTE 일치·기술 목록 일치 |
| AI 설정 | 본체의 시작 자본3210·행동 간격99 |
| 동맹 | 실제 Player2 방향 마스크14(자기2와1/3) |

이후 자연90프레임을 진행하고 시나리오 파일이 바뀌지 않음을 확인했다. 페이지/console 오류0·외부 HTTP(S) 요청0·렌더러 process/require 비노출이다. 초기 SP는 Go! 직후 관측이며90프레임 뒤 SP는 자연 경제 진행으로 달라질 수 있다. 포획/희생·특정 적 공격·승리는 재현하지 않았다. 보고서와 화면은 `elecpj/out/e1625-live-scenario-test/`에 있다. Test-Battle-Started 화면도 열어 확인했다.

## 회귀 검사

실제 파일/앱/State 집중4/4(75.937초)는 기존 편집 UI 검사2건과 보류 변경의 Guide 생성 전 저장·동시 변경 거부 후 같은 보류 문서 재시도2건이다. 첫 실행의 신규2건은 시험의 잘못된 API 이름(`script.mission`, ScenarioFiles의 `resolve`) 때문에 실패했으며 실제 `script.get`과 workspace 장치로 고친 뒤 통과했다.

제품/호스트 빌드64.521초/17.057초·lint·대응표·경계 검사가 통과했다. 전체 Electron394/394(346.483초, `elecpj/out/e1625-tests-full.log`)와 최종 lint도 통과했다. 실패·취소·미실행0이다. 대응표210행은 todo146·partial3·port39이며 웹 경계57파일/직접throw29곳·15파일을 유지한다. 정기 웹 전체는 E1624 Node26/22 각7135건 통과를 유지하며 다음 주기는 E1628 Node26이다. 원본/CD·AGENTS.md·README 개요는 변경하지 않았고 push하지 않는다.

첫 stage/커밋 시도는 H: 여유147456바이트 때문에 Git index.lock 쓰기에 실패했다. 이번 검사에서 새로 만든 ElectronProfile(약20.3MB)만 C:의 `%LOCALAPPDATA%/Temp/NetstormReborn-agent/E1625-ElectronProfile`로 옮기고 원래 위치에 junction을 두어 자료 경로를 보존했다. 원본·기존 검사 자료는 지우지 않았으며 그 뒤 로컬 커밋을 재시도했다.
