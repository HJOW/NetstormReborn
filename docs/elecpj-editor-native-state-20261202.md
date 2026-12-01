# 실제 앱 편집 State1/4·제품 ReadFort — WB04-E1585

`NetstormEditorState`가 같은 앱/Client와 보호 workspace를 사용해 요청의 pending/next만 예약한 뒤 실제 `RawLocalMissionState.poll()`에서 Native 준비→같은 GameWorld 게시→파일 전 HUD→전체 checkpoint→시나리오 기본 English→최종 UI를 실행한다. 공통 36DWORD 확정 뒤에만 실제 loaded/HUD를 공개하며 다음 Poll4는 별도로 소비한다. 새 상태 번호나 Guide/Login 준비를 만들어 넣지 않는다. 미션/다른 Native 상태는 기존 소비자에게 남기고 수신 callback 안의 전환을 미룬다.

제품 플랫폼은 기존 Edit 목록 명령을 유지하면서 ReadFort와 실제 앱 프레임의 `state.poll` 경계를 연결한다. 호스트 구현이 없는 웹은 기존 미션 Poll을 같은 위치에서 실행한다. 파일 장치/분배기는 첫 ReadFort까지 만들지 않는다. 실제 SoundPlayer의 비동기 준비 동안에는 같은 next 요청을 보존하고 완료 후 Native 준비를 실행한다. 준비 실패는 다음 프레임의 기존 앱 오류 경계로 전달한다.

연속 진입 시험에서 실제 장기 공장 목록이 같은 Player owner/행에 이미 연결된 경로를 발견했다. CPP `RawCampaignSession.cpp`의 Native 분기처럼 명시 준비 대여는 기존 `reuseOrBindFactory`를 사용한다. 실제 새 Player 초기화·기록 교체를 생략하지 않으며 다른 Client/행의 연결 거부도 유지한다. 보통 캠페인은 기존 새 목록 연결을 유지한다.

신규5건은 실제 앱/보호 IPC의 기존 TEST01·신규 파일, 두 번의 World/HUD 교체·다음 Poll4, 사용자 파일 경로의 늦은 실패와 부분 정리, 다른 State의 기존 소비자 유지, 제품 ReadFort/호스트 Poll을 검사한다. Node26 5/5(35.085초, `elecpj/out/e1585-input-final.log`)이다. 처음의 파일 정책 시험은 존재하지 않는 Config 키와 작업본 우선 catalog reader를 보호 원본으로 잘못 사용한 기대를 실제 namespace/보호 source 파일 읽기로 수정했다. 반복 진입의 목록 연결은 실제 제품 수정으로 해결했다.

공통 입력 프레임도 실제 Guide가 없을 때 Tutorial을 합성하지 않고 건너뛰도록 연결했다. Guide가 있으면 이전 준비 관문은 유지한다. CPP `UberGump.cpp`1559/1957의 선택적 Tutorial 사건 처리와 같다. Node22 관련22/22(85.214초, `elecpj/out/e1585-node22-verified.log`)도 통과했다.

실제 창 검사에서 첫 목록은50행만 보이므로 다음 페이지를 눌러 TEST01을 찾도록 시험을 보완했다. 색상 부호를 포함한 원문 라벨 대신 실제 글자 조각을 사용해 버튼 좌표를 읽는다. 네 번째 창 실행에서 실제 기존/신규 설치 뒤 입력 프레임의 Tutorial 필수 관문 오류를 발견했고 위 공통 입력 수정과 Node 검사로 보완했다. 최종 양쪽 lint/빌드는 통과했다. 웹 번들5,909,017BYTE·Electron 번들6,061,866BYTE다.

HJOW-Athlon(AGENTS 창 실행 예외)에서 `smoke-editor-state.mjs`로 실제 Electron 창을 실행했다. 별도 `elecpj/out/e1585-live-verified/UserData`만 사용하고 원본은 변경하지 않았다. 실제432행 목록의 다음 단추6회를 눌러 TEST01 행을 클릭했고, 같은 제품 ReadFort 명령으로 부재 파일 LiveEditorFresh도 열었다. 두 World 모두 자연40프레임 이상 뒤 phase4·loaded·도킹 HUD를 확인했다(관측 프레임187·247). 실제 화면 두 장을 확인했다. 페이지/console 오류0·렌더러 요청367건 중 외부HTTP0·process/require 노출 없음이다(`elecpj/out/e1585-live-verified/report.json`). 새 이름 입력 UI·객체 배치·섬 추가·승리/포획/희생 검사는 포함하지 않는다.

정기 웹 전체는 같은 공유 소스/번들을 유지하고 Node26→Node22 각7,118/7,118을 순차 완료했다(766.079초·783.187초). 두 실행 모두 실패/취소/미실행0이다([최종 근거](webpj-node26-node22-e1585-20261202.md)). 최종 Electron 전체293/293(175.387초, `elecpj/out/e1585-electron-verified.log`)도 통과했다. 전체는 호스트 빌드를 마친 뒤 실행해 산출물 교체와 겹치지 않았다. 실패/취소/미실행0이다. 기본 웹의 Chromium L2도 앞선 동일 Poll 경계에서1/1을 통과했다(30.1초, `extracted/e1585-chromium-l2.log`); 마지막 Guide 없는 입력 범위는 위 Node/실제 창과 정기 전체로 검사한다. 새 이름 입력·저장/종료·편집 전용 입력/섬/다리·시작 저장 질문/재접속·Guide 미션 요청은 별도 후속이다.
