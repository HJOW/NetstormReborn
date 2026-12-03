# 현재 Guide Fort 요청 작성기·Session Subscriber(E1629, EL-8b3a2e1)

## 범위와 근거

cpppj `client/MissionFortRequest.cpp`의 `WriteCurrentGuideFortRequest`를 `elecpj/src/editor/guide-fort-request.js`로 옮긴다. 기준 커밋은 `e003de1a6853f98b49f2d7f2a6b3c418babd0e6b`다. 웹의 기존 일반 Init 작성기는 Fort 재선택/네 이름 경로이므로 그대로 사용하고 Electron 전용 작성기를 웹 배포물에 넣지 않는다. 패킷 생성과 소유 복제는 이미 이식한 공유 `makeGuideMissionZone`·`captureMissionFortZone`을 그대로 사용한다.

순서는 같은 실제 Subscriber의 ID1/`Champion\0` 변경→복귀 뒤 현재 handle의 한 슬롯 Zone→현재9BYTE 주소·State7·포트→Zone 복제/핸들 기록→복제 뒤 현재 순번 증가다. 주소 마지막 DWORD의 상위3BYTE와 요청의 나머지 물리, 패킷의 예약 꼬리를 보존한다. Subscriber가 바꾼 주소/포트/handle과 복제가 바꾼 순번을 원문 위치에서 다시 읽는다. 선택 장치가 실패하면 그 전의 효과를 되돌리지 않는다.

## 검증

현재 `RawCampaignSession::ChangeFortSubscriber`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)의 실제 장치도 `session-fort-subscriber-change.js`에 연결했다. 같은 현재 Template9/fort 관문·handle·Client ID를 읽고 Config에는 바로 뒤의 실제 NUL을 포함한 span을 넘긴다. 저장은 기존 실제 `saveSessionFortSubscriber`, 통지는 같은 `templateState.changed`이며 별도 Session/Player/파일 모델을 만들지 않는다. 제품 Guide 소유권/State 호출자는 다음 단위에 남긴다.

`node --test elecpj/tests/guide-fort-request.test.mjs elecpj/tests/fort-subscriber-change.test.mjs`의 집중4/4(1.752초)를 통과했다. 원본 `cpppj/tests/fixtures/guide-fort-request-x86.tsv`의 요청144개와 기존 Subscriber54개를 각자 한 번씩 사용한다. 기대값은 원본 출력 열이며 요청144BYTE와 양옆16BYTE·현재 전역·handle64BYTE·Zone512BYTE·소유 복제86BYTE·trace 전체가 일치했다. Subscriber/duplicate 실패의 접두, 잘못된9BYTE/36DWORD 거부와 같은 입력 재시도도 검사했다. fixture 복사·수정·게임 실행은 하지 않았다.

실제 앱/보호 파일의 Session 집중2/2(21.885초)도 통과했다. 정상 이름/ID·이름 없는 변경·fort/manager 관문·선택 Config 실패를 같은 실제 World에서 확인했다. Template Subscriber 내용·사용자 Fort 실제 저장과 원본 설치 파일 보존, Player/World/전체 State·난수·loaded0도 확인했다.

첫 시험은 실제 MemStream 예약16KiB를 저장 길이로 읽어 실패했다. 원문의 +8 end로 비교하도록 고쳤다. 다음에는 Buffer/Uint8Array 표현 차이, 논리 `source`가 이관된 작업본을 반환하는 것을 물리 설치 원본으로 가정한 오류를 확인했다. 바이트 표현과 실제 설치/사용자 파일 경로를 구별해 고쳤으며 이 세 교정에서 제품 장치는 바꾸지 않았다.

최종 합동 집중6/6(18.714초)와 lint를 통과했다. renderer/host 빌드도64.871/9.921초에 성공했고 번들은6,189,346바이트다. 이 단위의 새 helper는 다음 제품 호출자에서 import하므로 현재 renderer 진입 번들은 E1628과 같다. 공유 웹 소스/번들5,916,417바이트는 변경하지 않았다.

Electron 전체404/404(414.021초), 실패·취소·미실행0과 대응표210행·경계57파일/직접 throw29곳도 통과했다. 전체 검사는 E1628 웹 Node26 종료 뒤 시작해 겹치지 않았다. 대응표는 기존 UberEditor partial·RawFortSubscriberChange port 행에 helper/장치와 근거만 덧붙였고 상태 집계는 유지한다.

집중 증거는 `elecpj/out/e1629-focused-final.log`, `e1629-lint-final.log`, `e1629-build.log`, `e1629-electron-full.log`와 앞선 Session 집중의 `e1630-subscriber-focused-complete.log`다. 제품의 현재 Guide 소유권 교체·State7 호출자는 후속 EL-8b3a2e2이며 제목42는e3다. 이 작성기/Session 검증을 실제 미션 전환 완료로 세지 않는다. 원본/CD·공유 웹 소스/번들·AGENTS.md·README 개요와 다른 세션 변경을 보존하고 push하지 않는다.
