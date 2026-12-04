# E1735 — 실제 메뉴·Guide 상태 인계

E1734의20~27/Challenge 로그인 뒤 일반 메뉴·Guide로 넘어갈 때 메타19~38 선택 조건이 실제 다음 예약을 삼키는 경계를 연결했다. 네트워크가 상태 번호를 별도 예약하거나 성공값을 쓰지 않고, 같은 다섯144BYTE의 next를 이미 존재하는 Native 부모가 소비한다.

## 같은 예약의 실제 소비자

`NetstormNetworkState.destination()`은 실제 메타 수명에서 범위 밖 next만 조회한다. Raw 실행이 대기 중이면 인계하지 않는다.12는 원문 공통 확정 상태라 같은 네트워크 Raw owner가 처리한다. 생성·조회로 소켓이나 난수를 진행하지 않는다.

플랫폼 slot2는 next3을 기존 `NetstormEditorState.pollMainMenu()`에 넘긴다. 이 부모는 실제 next3을 확인한 뒤 기존 Native State3·Fort 준비/정리·음악·HUD·안내·후처리를 실행한다. 같은 LocalState/Player/Core/Gump/파일 장치를 사용한다. 다음4는 기존 메뉴 owner가 다음 Poll에서 확정하고 메타 owner는 비활성이 된다. 미연결 대상은 명시 오류로 남긴다.

음향이 아직 없으면 기존 `_prepareCampaignAudio()`를 한 번 기다리는 동안 current/phase/next3을 보존한다. 준비 실패는 기존 error 장부로 전달한다. UI·Fort 정리를 음향 준비보다 앞당기지 않는다.

next7은 먼저 실제 편집/준비 Fort의 기존 Guide 소비자를 선택한다. World가 없고 같은 Guide의 요청이 대기 중이면 공유 앱의 기존 `runCampaignRequestFrame`/State7에 맡긴다. 새 World·Script·Runtime·요청 사본을 만들어 인계하지 않는다. CS 메타 World 자체의 State7·수송 인계는 EL-9d/e/g에 남는다.

## 실제 버전 안내 수정

1Dh major 버전 거부의 실제 앱 검사를 통해 `showNativePacketTell`이 미구현 일반 스크립트 명령 `Tell`에 전달되던 문제를 확인했다. 같은 현재 앱의 `_openTell()`에 연결해 실제 `MetaVerDiff` 창을 연다. Root0Fh도 같은 Client menu 장치를 공유한다. 버전 거부 뒤 subscriber·현재12/응답0·Raw 확정과 메타 Poll 수명 반납 순서는 그대로다.

## Fort 선행 감사

일반 State3 준비는 이미 `native-fort-state.js`의 `prepareNativeFortState(false)`가 담당한다. 실제 Client 정리→새 내부 전송→Fort/Core/Renderer/Chunk/옵션 준비이며, 메타 실패 복귀도 이 몸체를 재사용한다.

CPP `NativeFortPreparation.cpp`의 공개 본문은 `PrepareNativeFortDescend`다. 읽기 전용 경고·현재 Territory 선택/120BYTE 읽기→섬/Chunk/생산 dirty→Territory 쓰기→전체 snapshot이 목적이다. 일반 메뉴 준비 전체와 같은 이름으로 취급하지 않는다. `ClientChallengeGlobals`의 CS21328BYTE·포인터/할당·공통 좌표·투영·참가자/전투·배열/이미지와 이 Descend 본문은 아직 이식하지 않았으며 대응표 todo를 유지한다. EL-9c3b 후속을 두 단위로 나눴다.

## 검사와 자료

실제 Netstorm/Fort 설치 fixture·보호 파일/main 소켓·Root worker·앱 프레임에서 다음을 확인했다.

- 실제 TCP11이 열린 실패20에서 다음3을 예약하고 Native 메뉴3/다음4로 복귀한다. 실제 TCP11은 정리되고 같은 Fort 모드·Core/Player·빈 Fort 이름·일반 메뉴를 유지한다. 다음 Poll4 뒤 메타/메뉴 Poll을 중복 실행하지 않는다.
- 메타27에서 실제 Tutorial1 Guide가 예약한 같은7/요청을 공유 앱이 소비한다. 같은 Script/Runtime으로 새 내부 미션 World가 생성되고 phase8/old7/next9가 된다. 공격·포획·희생·승리 검사는 하지 않았다.
- 실제 음향 준비 지연 동안 두 Poll에서 phase20/next3을 보존하고 한 번만 준비한다. 실제 비활성 음향 생성 뒤 Native3/4를 실행한다.
- nullable 연결의 실제 canonical1Dh 버전 거부에서 Native Tell 창·같은 subscriber/phase12/old23·응답0·next0과 메타 owner 반납을 확인했다.

E1734 CPP1Dh fixture의 빈 마지막 로그 열과 SHA-256도 Windows 체크아웃에서 유지하도록 `.gitattributes`에 해당 TSV·출처·두 수집 도구의 규칙을 추가했다. 기존 fixture 데이터는 바꾸지 않았다.

최종 정기 Electron 전체 **937/937**(Node v26.13.0, 460.754523초), 웹 관련 **10/10**(68.382108초), lint·Electron renderer/host 빌드·대응표211행·경계57파일/29곳을 통과했다. 실패·취소·미실행0이며 전체 회귀에 위 새 인계4검사가 모두 포함된다. 웹 관련 검사는 원본 State3 82관측·실제 Tutorial1 요청/로그인·요청 교체/실패·번들 신선도/분리다. 빌드→Electron 전체→웹 관련을 순차 실행했다. 다음 Electron 전체는 E1738, 웹 Node26→Node22 전체는 E1736이다.

검사 초기에는 표면 모드의 bool false를 숫자0과 직접 비교하고, 매조회 새 외곽 뷰를 반환하는 Guide.current() 전체의 참조 동일성을 요구했다. 현재 원문의 논리 모드와 같은 Script/Runtime 정체성을 비교하도록 검사 기대를 교정했다. 음향 fixture에 빠진 실제 Settings owner도 추가한 뒤 실제 비활성 음향 준비를 사용했다. 제품 동작을 이 기대에 맞춰 바꾸지 않았다. 실제 제품 문제는 위 Tell 연결 누락이며 이를 수정한 최종 전체가 통과했다.

Git 제외 로그는 `elecpj/out/e1735-{handoff,version-tell,audio,focused,final-lint,build,electron-full}.log`와 `webpj/extracted/e1735-related.log`다. `handoff/focused`의 앞선 실패는 위 교정 전 기록이고 최종937 전체가 현재 코드의 결과다. 공유 웹 소스/번들은 변경하지 않았고 실제 게임 창은 열지 않았다.

## 남은 작업

다음은 ClientChallengeGlobals의 장기 CS/좌표 owner와 필요한 공개 API, FortDescend/Territory 선행을 실제 소비 경계로 나누어 이식하는 것이다. 제품 LAN 옵션 메뉴는 EL-9c3c, 검색 재송신·만료의 개발/새 배포 두 창은 EL-9c3a2/a3, 메타19/28~33·CS 표시/정리·직접 Run의 큰 부모 인계·World 수송은 EL-9d/e/g에 남는다. 일반 Fort 복귀 검사를 전체 메타 장면 완료로 세지 않는다.
