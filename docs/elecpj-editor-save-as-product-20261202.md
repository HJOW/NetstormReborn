# 같은 편집 World의 Save as 이름 저장 연결 — WB04-E1589

`NewFort,1`이 실제 이름 창을 Save as 모드로 열고, 확인 때의 같은 Template owner 헤더20BYTE를 읽는다. 원문 부모가 manager가 있을 때 readonly DWORD를 먼저0으로 만든 다음, 현재 English/요청 언어 시나리오를 복사하고 기존 전체 이름 부모 `SessionEditorFortNames.set`의 snapshot→Notify→파일 저장을 실행한다. 같은 World/Session을 계속 사용하며 State1 재설치를 합성하지 않는다. 원본 디렉터리는 수정하지 않는다.

`NetstormEditorState`가 자신이 게시한 정상 checkpoint·같은 현재 World/Session·실제 Editor 여부를 검사하고 현재 헤더를 제공한다. 시나리오 충돌/저장 실패는 이름 창의 실제 reportError 경계에 도달한다. 이전 이름/World와 입력 문자열을 남기며 readonly 접두는 되돌리지 않는다. 같은 입력으로 재시도할 수 있다. 반납되거나 다른 세대 World의 저장 장치를 재사용하지 않는다.

신규2건을 포함한 실제 앱/보호 IPC 집중5건은 Node26에서5/5(60.138초, `elecpj/out/e1589-save-as-second.log`) 통과했다. 기존 TEST01에서 Saved Copy 저장→제품 catalog 구조 검사→같은 앱에서 실제 재열기·State4/loaded와 보호 source 바이트 보존, 시나리오 충돌→모달/기존 이름/World/next 유지→같은 입력 재시도를 확인했다. 첫 검사는 State 설치가 예약한 AddIsland 명령보다 사용자 명령을 먼저 관측해 실패했다. 자연 프레임과 같이 실제 입력 부모가 기존 설치 예약 큐를 소비한 뒤 Save as를 실행하도록 시험 순서를 정정했다. 큐를 임의로 비우지 않았다.

이 단위 당시 원본 편집 메뉴막대의 Edit ▸ Save as... 선택지는 미연결이었다. 이후E1590에서 실제 마우스 선택을 연결하고 검사했다([메뉴막대](elecpj-editor-menu-bar-20261202.md)). 이 단위는 실제 HTML/제품 NewFort 명령·모달/저장 부모이며, 실제 메뉴·CPP 교차 열기·편집 종료/State3·보류 시나리오 UI는 후속이다. cpppj 대조 기준은 `UberEditor.inc`의452b8a9d4122f8104060daeb6d202a639041b463이며 원본 이름 부모288관측은E1586 검증을 사용한다. 최종 Node22 이름 부모/UI 포함12/12(164.118초, `e1589-node22-focused.log`), Electron lint/운영 renderer+host 빌드를 통과했다. 기본 웹 WWW/번들은 변경하지 않았다.

실제 Electron 창(`HJOW-Athlon`, 실행 확인 예외)은 `elecpj/out/e1589-live-save-as/report.json`에 기록했다. 실제 목록 TEST01 선택/40프레임 뒤 제품 NewFort,1 명령→실제 이름 창/Home/Shift-End/문자/Enter로 LiveSavedCopy 저장→40프레임→제품 ReadFort로 저장본 재열기/40프레임이다. 세 단계 editor1·loaded/worldBound true, 프레임161/305/382다. 저장 직후 같은 World·재열기 뒤 새 World의 실제 객체 동일성도 검사했고 파일 존재를 보호 IPC로 읽었다. 페이지/console오류0·renderer요청367·외부HTTP0·process/require 비노출이다. 실제 Save as 창과 저장본 재열기 화면의 지형/건물/팔레트를 시각 확인했다. 원본 화면과의 픽셀 동일성 또는 CPP 교차 열기 완료로 세지 않는다.

최종 Electron 전체305/305(266.788초, `elecpj/out/e1589-electron-tests.log`)을 통과했다. Electron 운영 번들은6,078,480바이트다.
