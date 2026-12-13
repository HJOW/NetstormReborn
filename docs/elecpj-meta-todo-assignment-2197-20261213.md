# 미배정 멀티플레이13행의 구현 담당 (E2197)

메타 구현 전 미배정13행을 C++ 제품1465 `e2b0cf431`의 실제 호출 관계에 따라 배정했다. `elecpj/PORT_MAP.tsv` note에 같은 ID를 기록했다. **13행의 status는 모두 todo로 유지**하고 elec/base는 구현·대조 뒤에 갱신한다. 새 행 추가 없이 대응표228행의 분모·집계도 유지한다.

| C++ 단위 | 실제 호출 관계 | 담당·완료 기준 |
| --- | --- | --- |
| `HtmlZsend` | `UberGump` HTML metadata.send→`SendHtmlZsend`, 일반 RequestMenu 입력→`SendRequestMenu`→현재11번 연결 | **EL-9d3a-html**. 274BYTE 87h writer·세 문자열/RequestMenu 부분 쓰기 순서·현재 연결 송신 대조. 외부 사이트 송신 기능을 추가하지 않는다. |
| `HudNsInfoMeta` | `RawMenuControls` 자식/루트 geometry→`LayoutMetaNsInfo`·`LayoutMetaPlayerInfo`·`LayoutMetaBattleInfo`, 같은 CS의 `RefreshNsInfoRoster` | **EL-9d2a-hud**(루트/참가자)와 **EL-9d2b-hud**(전투 설정). 39명 정렬·현재 노드/CS·자식 배치·표시 대조. 두 범위가 끝나야 행을 닫는다. |
| `HudPlayerButtonDraw` | `RawMenuControls::Draw`의 nsButtons 분기→`DrawPlayerInfoButton` | **EL-9d3b-button**. 특수 버튼의 현재 value/pressed·색·TYPE/L 그림 출력 비교. |
| `NativeBattleInfoInput` | `RawMenuControls` 전투 패널 입력→`HandleNativeBattleInfo`→선택 메뉴/현재87BYTE 변경·재부착·송신 | **EL-9d3a-battle**. 실제 입력·변경 순서·갱신/송신 비교. |
| `NativeBattleInfoMenus` | 위 sort/options/option/exclude/remove 콜백→`BuildBattle*Menu`5종 | **EL-9d3a-battle**. 현재TYPE·기술/제외 조건·문자열 정체성과 controlled 메뉴 수명 비교. |
| `NativeCameraRig` | `ClientMetaPacketReceivers` 자기 참가자·`MetaConnectionRuntime`→`StartClientMetaIntroCamera`/재목표 설정 | **EL-9d1c-rig**. 같은 Kernel/ProcessForm·현재owner·animating 증감, 기존Rig 재사용·입장/종료 비교. |
| `NativeIslandRig` | `ClientMetaPacketReceivers` 참가자/전투→`EnterNative*Rig`/`MoveNativeParticipantRig`/`LeaveNativeIslandRig`. `ClientRendererFrame`·`ClientMetaSpriteDraw`가 현재Rig 조회 | **EL-9d1c-rig**(생성/수명)와 **EL-9d3b-rig**(그림). 같은CS 이미지/Pool·Gump·Kernel의 섬 이동/삭제/표시 비교. |
| `NativeNsInfoInput` | `RawMenuControls` NSInfo 입력→`HandleNativeNsInfo`→현재 정렬표·참가자 메뉴/center/status | **EL-9d3a-ns**. 현재CS 선택/중심 이동·1fh 송신·미처리 입력 BaseHelp 인계 비교. |
| `NativePlayerInfoInput` | `RawMenuControls` 참가자 입력→`HandleNativePlayerInfo`→현재 슬롯/ready/start·67h/1fh 송신 | **EL-9d3a-player**. 자기/다른 참가자 실제 버튼/선택·준비/시작·추방 확인 비교. |
| `NativeSpring3d` | CameraRig·IslandRig의 `Spring()`→같은 내장0x5c 필드 Initialize/Target/Advance | **EL-9d1b-spring**. float 저장 비트·엄격한1/30초 경계·fast/cameraHeight 참조·완료 비트 비교 후 d1c-rig에서 소비. |
| `RawNsInfoContext.h` | `UberGump`가 현재Client/CS/번역/송신을 구성해 `RawButtonControls`/`RawMenuControls`·`ClientMetaPlayerMenu`에 대여 | **EL-9d3a-context**. 장기owner 공유·UI/World 교체 뒤 현재값·콜백/문자열 수명과 반납 검사. |
| `RawBattleOptionMutation` | `NativeBattleInfoInput`/Menus→Cycle/Set/Add/Remove/Excluded. `UberGump`도 현재 전역 제외 판정에 사용 | **EL-9d2b-options**(87BYTE 본체)와 **EL-9d3a-battle**(입력). BYTE 순환·중복·count 상한·음향 전후 변경 순서 대조. |
| `RawBattleOptionText` | `HudNsInfoMeta`·`NativeBattleInfoMenus`·Mutation·`UberGump`→22레코드 이름/선택 표시·원문 포인터 식별 | **EL-9d2b-options**와 **EL-9d3a-battle**. 포함 최댓값·표시 번역 조건·원문 포인터 정체성 대조. 원문 포인터 값을 호스트 참조로 사용하지 않는다. |

기존 공유 `hud-ns-info-create.js`·`hud-ns-info.js`는 일반HUD 생성, `client-ns-info-globals.js`는 장기 저장소, `raw-battle-option-slots.js`는 기존 슬롯 규칙이다. 이들의 존재만으로 메타 배치/입력/표시·22선택 문자열표/변경 본체를 구현 완료로 판정하지 않는다. 공유 코드에 연결할 때 양쪽 판본 검사·웹 배포 경계를 지킨다.

대응표의 낡은 CP1465 대조 대기 주석도 E2057~E2062 편집/일반 입력 검증 완료로 현행화했다. 제품 소스·번들·보호 원본 변경과 게임/창 실행은 없다.

Electron 대응표228행·공유 경계57파일/throw28곳·Node26/22 대응표 검사 각4/4·양쪽 lint·git diff --check가 통과했다. E2194~E2197 네 비회귀 단위 뒤 정기 웹 Node26 전체7,344/7,344(195,147.9558ms, 실패/취소/skip/todo0)도 통과했다. 현재 회귀 주기는 Electron2/3·웹 Node26 0/4·Node22 2/8이다.
