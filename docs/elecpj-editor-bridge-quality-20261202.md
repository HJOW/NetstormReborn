# 편집 다리 품질과 실제 전체 변경 — WB04-E1597

cpppj `o/RawBridgeEditor.cpp`(ea21e0e8a2e79db0e2ca5424bd053c65d8c8e4ad)의 전체/개별/순환 부모를 Electron 전용 `raw-bridge-editor.js`로 옮겼다. 기존 공유 Bridge의 원본 Cracked/Normal 프레임 탐색과 같은 GameRandom을 사용한다. RawBridgeEditor의 원본 PATCH 물리·SID1 선행 증가·free만 건너뛰는 iterator·초기 end/현재 capacity 차이·BYTE 수명 쓰기·NotifySurface·현재 TYPE 재조회·직접 프레임 DWORD·+88 갱신을 보존한다.

Hard는 같은 방향/P/0x40 후보의 원래 표 순서 첫256개에서 같은 게임 난수를 소비한다. Cycle은 flags2를20/40 분기마다 다시 읽으며 frames callback 전의 프레임을 보관한다. 비편집 SetOne은 SID를 읽지 않고, 미지원 DWORD 품질은 하위 장치를 요구하지 않는다. Cracked/Normal 후보가 없을 때 앞선 수명 쓰기를 되돌리지 않는다. 원문에 없는 할당·owner·dead 필터나 저장/해시 재등록을 추가하지 않는다.

기존 보호 원본 PE 자료 `cpppj/tests/fixtures/editor-bridges-x86.tsv`30행·`editor-bridge-one-x86.tsv`240행·`editor-bridge-cycle-x86.tsv`120행을 모두 비교한다. 새 수집이나 원본 게임 실행은 없다. 시험은 입력 열만 실행하고 전체 풀·원문50BYTE 슬롯·표시 trace·난수·free 개수를 기대 출력 열과 비교하며 LF SHA256을 고정한다. 최초 집중5/5(3.845초)은390관측과 선택 실패/flags 재조회/프레임 callback 보관을 통과했다.

제품 `SetAllBridge`는 같은 실제 편집 Session의 Core 풀/프레임/NotifySurface/표시 갱신/게임 난수를 빌린다. 원본0x020000d6을 같은 입력 큐에 넣고 기존 Guide/Gump 우선·뗌 거부 뒤 y의 DWORD를 적용한다. Edit ▸ Set All Bridge의 Cracked/Normal/Hard가 활성화된다. 개별 품질과 Ctrl 순환은 순수 부모까지 이식했으며 해당 객체 메뉴/편집 포인터 접합은 아직 후속이다.

초기 제품 시험에서 unsigned0xffffffff를 signed 입력 큐에 직접 넣어 거부됐으므로 script는 signed y로 예약하고 실행 경계에서 DWORD로 해석하도록 고쳤다. 실제 Core 프레임은 코드 배열을 담은 래퍼이므로 장치가 `.codes`를 빌리도록 고쳤다. 그 뒤 제품 집중1/1(11.339초)은 실제 TEST01 다리의 Hard 변경·같은 World·전체 Native 상태/파일/free 수 보존·미지원 품질/뗌·난수 소비를 통과했다. 원본 판정이나 게임 시각 검사를 약화하지 않았다.

최종 lint·renderer/host 빌드·대응표210행(todo159/port28)·경계57파일을 통과했다. Electron 운영 번들은6,098,619바이트다.

실제 Electron 창 `elecpj/out/e1597-live-final/report.json`에서 Edit ▸ Set All Bridge ▸ Hard/Normal/Cracked를 차례로 마우스로 선택했다. 각 단계897개 실제 다리와 free25,161·같은 World/loaded·State4/next0·작업 Fort 파일 보존을 확인했고 각 선택 뒤 자연40프레임 이상을 기다렸다(프레임244/333/422). 페이지/console 오류0·요청366개/외부HTTP0이다. Hard/Cracked PNG의 실제 다리 외관 변경도 육안 확인했다. 최초 실제 창 시험의 Normal 난수 동일성 가정은40프레임 동안 다른 실제 소비자도 공유 난수를 쓰므로 잘못된 도구 단정이었다. 이 단독 명령 계약은 자연 프레임을 돌리지 않는 제품 집중 검사에서 확인하고 실제 창은 순수 관측 난수값만 기록하도록 고쳐 재검증했다. 실패 자료는 처음 결과 폴더에 보존했다.

원본 개별 품질 수집 근거는 [CPP 단위516](exe/cpp-bridge-quality-menu-20261028.md)도 참고한다. Electron 전체332/332(305.423초, `elecpj/out/e1597-electron-tests.log`)도 통과했다. Node22 관련24/24(269.310초, `elecpj/out/e1597-node22-related.log`)도 통과했다. 모든 확정 검사 fail/cancel/skip0이다. 다음 정기 웹 전체는E1600 Node26→Node22이며 이 단위는 웹 소스/번들을 바꾸지 않았다. 웹 소스/운영 번들은 변경하지 않는다. 섬 UI·개별 객체 메뉴·Ctrl 포인터는 미완료다.
