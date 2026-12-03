# 현재 Guide 요청 소유권과 State7 제품 인계(E1630, EL-8b3a2e2)

## 연결과 근거

cpppj `UberGump::RequestCurrentGuideFort`와 `UberEditor.inc`의 파일 뒤 미션 조기 반환을 연결한다. 근거는 `MissionFortRequest.cpp`의 `e003de1a6853f98b49f2d7f2a6b3c418babd0e6b`, 현재 `RawCampaignSession.cpp`의 `c7cc50ab025acaf574988e8ebceebfaff79435ed`와 `CampaignNativeFortContinuationTests.inc`의 실제 Guide 조기 반환 시험이다. 새 재디컴파일/원본 실행은 하지 않았다.

공유 `ClientCampaignGuide.queueFortRequest(prepare)`는 현재 미션과 빈 지연 큐를 요구하고 미소비 이미지를 덮지 않는다. 새 이미지를 작성한 뒤에만 소유하고 기존 `LoadMissionFort` 큐에 예약한다. 작성 실패는 이전 요청을 유지하며, 소비된 이전 이미지만 새 객체로 교체한다. 일반 웹 Init의 기존 `#requestFort` 경로는 변경하지 않는다. 새 API는 플랫폼 이름이나 파일/Node 장치를 포함하지 않는다.

Electron의 `requestNetstormGuideFort`는 같은 실제 앱/Client/World/Session/실행 중 checkpoint만 빌린다. E1629의 실제 Subscriber/작성기를 사용하고 현재 Fort·다음144BYTE·순번·86BYTE Zone을 같은 Guide에 보관한다. 파일 뒤 조기 반환은 World 적재·UI/loaded 공개·공통 phase 확정을 건너뛰고 next7만 남긴다. 다음 Poll에서 같은 요청을 소비하며 State7 캡처→정리→음악/정지→새 실제 World→State8 내부 접속을 실행한다. 기존 Test Battle도 같은 앱 미션 부모를 사용하며 이전 Editor/mode1 관문을 유지한다.

## 파일만 적재된 Fort의 정리

실제 비편집 State3 continuation에서 파일 뒤 미션 요청까지는 정상이나 다음7의 정리가 미완료 World의 전체 Fort snapshot을 호출해 실패했다. 처음에는 시험 finally의 같은 저장 실패가 원래 실패를 덮었고, 미완료 시험 World의 직접 반납으로 원인을 드러냈다. 공개 snapshot의 `loaded` guard는 cpppj와 JS 양쪽에 있으며 이 guard는 유지한다. cpppj 제품에서 이 후속 정리까지 새로 실행해 재현한 것으로 세지 않는다.

원문의 이 분기는 파일 뒤 World 적재를 실행하지 않는다. 미완료 Runtime 컨테이너에 World 저장 계산을 요구하지 않도록 앱 정리 어댑터의 기존 외부 `saveFort` 장치를 선택적으로 전달한다. Electron은 같은 미완료 checkpoint/owner·Client Template·현재 manager를 확인한 뒤 실제 Template Notify/파일 저장으로 이미 읽은 자료를 보존한다. World/State 전체 정리와 Runtime 반납 순서는 그대로 실행한다. 기본 웹과 일반 완료 World의 저장은 기존 Session snapshot을 사용한다.

실제 시험은 이 분기에서 공개 snapshot이 계속 거부되는 것과, State7 전후 Fort 전체 파일 바이트가 같은 것을 확인한다. Objects/Deck을 빈 World의 값으로 덮거나 완료 표식을 앞당기지 않는다.

## 검사 범위

공유 Guide/Script/지연 큐의 소유권 집중7/7(0.421초)을 먼저 통과했다. Client 외곽은 명시 계약이며 World/플레이 검증으로 세지 않는다. 미소비/다른 지연 명령/반납 관문, 실제 새 요청 소유와 소비된 이전 객체의 교체, 작성 실패/재시도를 검사한다.

실제 앱/보호 파일의 집중2건은 Native 제목 callback의 current2/이름 선택으로 State3 continuation을 고르고 앞단1회·이전 phase/old 전체 보존·current2/next7·loaded0/HUD 미공개·Champion/86BYTE를 확인한다. 이어 같은 요청이 실제 새 World와 State8로 인계된다. 다른 검사는 실제 Test Battle Init/첫 State7이 소비한 이미지를 같은 Script/Runtime에서 교체하고, 파일 뒤 current1/next7·phase 보존과 두 번째 실제 World 인계를 확인한다. 미션 시작 대기까지의 API 경계 검사이며 자연 UI의 희귀 분기나 자연 승패를 재현한 것으로 세지 않는다.

최종 관련 웹 집중27/27(9.523초), 실제 앱 집중2/2(22.117초)와 양쪽 lint·웹 경계57파일/직접 throw29곳이 통과했다. 실제 앱은 설치 전 공개 snapshot 거부·정리 전후 전체 파일 바이트 동일·다음 State8도 확인한다. 최종 웹 빌드68.367초, Electron renderer/host38.668/5.743초이며 번들은 각각5,916,945/6,195,584바이트다. 최종 소스 편집을 끝내고 순차 빌드했다.

실제 Electron 창의 TEST01 Test Battle 진입/Go!·자연90프레임·편집 복귀·ReturnedTestCopy 저장·메인 메뉴·재열기를 통과했다. 전체7,267자산의 TYPE/owner/좌표와 English 보존·페이지/console 오류0·HTTP(S) 요청0·렌더러 Node 비노출을 확인했고 복귀/메뉴 PNG도 검토했다. 이 검사는 일반 Test Battle 회귀이며 희귀 Guide continuation의 자연 UI 도달로 세지 않는다.

Chromium 고정 시각4/4(2.6분)도 통과했다. 같은 입력의 두 실행과4:3·16:9·16:10의90/130프레임 화면/덤프를 기존 cpppj 오라클과 대조하며 논리 화면 차이는0이다. 표준 AudioContext의 무출력 sink를 선택해 실제 엔진/시계를 유지했고 청취 검증으로 세지 않는다.

최종 번들 신선도/웹·Electron 분리3/3(110.705초)과 양쪽 대응표/공유 경계도 통과했다. 웹은 고정 대상 partial/todo0이고 Electron210행의 기존 상태 집계를 유지했다.

Electron 전체406/406(510.596초), 실패·취소·미실행0을 최종 통과했다. Chromium·신선도와 전체 검사는 순차 실행했고 제품 소스/번들을 고정했다. 웹 정기 전체는 E1628 Node26 7,137건을 유지하며 새 공유 소유권 검사3건을 포함하는 다음 정기 Node26→Node22는E1632다.

집중/빌드 증거는 `elecpj/out/e1630-guide-owner-focused.log`, `e1630-web-focused.log`, `e1630-product-focused-final.log`, `e1630-web-lint-final.log`, `e1630-electron-lint-final.log`, `e1630-web-build.log`, `e1630-electron-build.log`, `e1630-bundle-focused.log`, `e1630-electron-full.log`다. 실제 창은 `e1630-live-return/report.json`·PNG, Chromium은 `e1630-web-fixed.log`다. 최초 실패는 `e1630-product-focused.log`와 `e1630-product-focused-unmasked.log`에 남겼다. 제목42는 다음 EL-8b3a2e3이며 LAN 복구/Yes 재접속도 남는다. 원본/CD·AGENTS.md·README 개요·다른 세션 변경은 보존하고 push하지 않는다.
