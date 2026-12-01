# 공유 World 설치 확장 경계 — WB04-E1552

일반 캠페인 기본 동작을 유지하면서 설치 부모가 같은 Session의 모드·Template·일반 Fort 하위를 조립할 경계를 추가했다. 구현 정책은 `elecpj/src/editor`에 두며 웹 제품에는 Electron 모듈 import를 추가하지 않았다. CPP 대조 기준은 `RawCampaignSession.cpp`의 `c7cc50ab025acaf574988e8ebceebfaff79435ed`이다.

`services.worldInstall.configureOwner(owner)`는 공통 Player/SP와 진단 준비가 끝난 뒤 첫 파생 모듈 전에 실행한다. `prepareTemplate(owner, fort)`와 `existingFort(owner, objects)`는 `connectWorldInstall`/`RawCampaignSessionInstall.bind`에 명시적으로 전달한다. 전자는 기본 캠페인 Template 선택을 대신하고 후자는 같은 Runtime이 만든 실제 Objects를 받는다. 이 둘은 함께 있어야 한다. 기본 호출은 종전의 지연 미션/이미지/논리 Fort 선택을 그대로 따른다.

명시 준비가 실패하면 이미 쓴 header·선택 상태를 보존하고 기본 캠페인으로 대체하지 않는다. 진입 표식을 먼저 써 재실행도 막는다. 확장 자체는 World를 읽거나 loaded를 켜지 않는다. 준비된 World/Player 대여와 전체 편집 checkpoint·제품 GUI는 후속이다.

## 검증과 교정

같은 실제 owner의 기존4번 Template 보존·같은 Pool/Runtime.Objects 대여, 준비 실패의 부분 manager와 반복 금지, Player/SP 뒤·파생 모듈 전의 모드 준비를 확인했다. 기본 캠페인의 기존 설치/지연 파일/중복 이미지/사제 준비·섬 배치 시험을 유지했다.

처음 모드 callback을 공통 진단 준비보다 앞에 두었을 때 후속 편집 검사에서 `assetState.inBattle`이 다시 true가 됐다. 공통 준비 뒤로 옮겨 첫 객체 전의 실제 편집 모드를 보존했다. 초기 Electron 전체 검사의 경계 목록1건 실패는 소스 해시 갱신으로 보완했다. 표지59파일·직접throw29곳/15파일의 분류는 변하지 않았다.

정기 Node26/Node22 전체는 `extracted/webpj-e1552-node26-tests.log`·`webpj-e1552-node22-tests.log`로 순차 진행한다. 최종 모드 순서 수정 중 먼저 시작된 Node26 검사에서 이전 번들과 현재 소스의 불일치1건을 잡았다. 최종 소스로 웹·Electron을 다시 빌드했으며, 결과 확정 전에는 이 전체 회귀를 통과로 세지 않는다.

최종 웹 번들은5,901,064BYTE(한도9,900,000), Electron 렌더러는5,921,240BYTE다. 빌드는 `webpj-e1552-build-stable.log`·`elecpj/out/e1552-build-stable.log`에 기록했다. 최종 번들 바이트 동일성·분리 경계·설치 관련14/14(163.395초, `webpj-e1552-related-final.log`)와 웹 lint(`webpj-e1552-lint-stable.log`)가 통과했다. Electron은 후속E1553/1554 집중4건을 포함한 현재 작업본 전체163/163(99.872초, `elecpj/out/e1554-electron-tests.log`)·lint가 통과했고 대응표/경계 목록도 일치한다. 정기 전체의 최종 집계는 종료 후 인계한다.
