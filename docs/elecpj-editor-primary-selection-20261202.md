# 편집 일반 좌클릭과 Ctrl 다리 순환 — WB04-E1598

cpppj `client/GameWorld.cpp`의 SelectFromPointer 후처리(기준 a3bea51fa0729e30332302799c4fdedf16effe93)를 같은 실제 Editor 설치 owner에 연결했다. 공유 GameWorld는 Select·특수 포인터 진단 뒤에 명시 호스트의 `editorPrimarySelection`을 호출한다. 웹 기본 경로는 같고 장치 없는 편집 경로는 이전 미연결 진단을 유지한다. 공유 소스에는 Electron import나 전용 장치를 넣지 않는다.

Electron의 `finishNetstormEditorPrimarySelection`은 기존 원본256관측의 `finishEditorPrimarySelection`과 `followEditorObjectOwner`를 사용한다. 현재 선택을 뒤늦게 읽고, Ctrl이면 owner가 로컬과 다를 때 실제 가상 owner 변경 뒤 Core를 따라가며, 같고 다리 genus이면 실제 품질 순환 뒤 Core를 따라간다. 일반 클릭은 품질을 바꾸지 않는다. Core 선택은 같은 Player·현재 metamap·slot1을 사용하고 원문 재그리기는 같은 owner.worldRedraw(Kencloud 전역)를 증가시킨다. MapRevision으로 바꾸거나 Select 반환값을 현재 선택으로 대체하지 않는다.

다리 하위는 `makeSessionBridgeEditor`로 옮겨 전체 메뉴와 Ctrl 순환이 같은 실제 풀/프레임/게임 난수·NotifySurface·표시 갱신을 사용한다. 코드 배열은 실제 프레임 래퍼의 `.codes`를 빌린다. 새 World/Player/난수·파일 저장은 만들지 않는다.

제품 집중1/1(13.132초)은 TEST01의 실제 자기 보통 다리를 일반 선택하고 Ctrl로 Hard→Cracked→Normal을 순환했다. 같은 Native 선택·Core·World/loaded·State4·Fort 파일을 보존했다. 실제 공통 owner API로 상대 다리 입력을 준비한 뒤 Ctrl의 owner 변경/프레임 보존과 일반 클릭의 상대 Core 추적도 검사했다. 이 준비를 실제 창에서 상대 다리를 조작한 증거로 세지 않는다. 기존 전체 품질 메뉴 집중1/1(13.084초)도 통과했다. 직접 조립한 UI의 장치 부재 경계는 이전 미연결 오류와 앞선 실제 선택을 확인한다.

양쪽 lint와 운영 빌드를 통과했다. 웹 번들은5,910,629바이트이며 경계 표지는57파일/직접throw29곳·15파일이다. Electron 번들은6,100,720바이트다.

실제 Electron 창 `elecpj/out/e1598-live-primary/report.json`에서 실제 픽셀 hit으로 찾은 자기 다리 SID16336에 일반 클릭과 Control 키+마우스 클릭 세 번을 보냈다. 선택/owner/프레임/loaded/State를 쓰지 않았으며 프레임26→28→27→26(보통→Hard→Cracked→보통)·같은 선택/World·owner/local1·Template1·State4/next0·Fort 파일 보존을 관측했다. 자연 프레임은188/214/240/267이며 재그리기 전역은 프레임 소비 뒤0으로 읽힌다(즉시 +1은 제품 집중 검사가 대조한다). 페이지/console 오류0·요청366개/외부HTTP0이고 Node API는 undefined다. 일반 선택/Hard PNG의 실제 다리 외관도 육안 확인했다. HJOW-Athlon은 AGENTS.md 창 실행 확인 예외 호스트이며 원본 실행 파일을 실행하지 않았다.

Node26 웹 관련12/12(148.269초, `extracted/webpj-e1598-related.log`)을 통과했다. 원본 선택 후처리256관측·별도 SetOwner256관측·일반 캠페인 적재/좌클릭·Electron 분리·운영 번들 재빌드 바이트 일치를 포함한다. 양쪽 최종 lint도 통과했다. Electron 전체333/333(240.463초, `elecpj/out/e1598-electron-tests.log`)도 통과했다. Node22 관련24/24(220.966초, `elecpj/out/e1598-node22-related.log`)도 통과했다. 모든 확정 검사 fail/cancel/skip0이며 다음 정기 웹 전체는E1600 Node26→Node22다. 일반/Control 선택 후처리만 이번 범위이며 편집 객체 우클릭·취득/이동/배치·섬 UI는 계속 후속이다.
