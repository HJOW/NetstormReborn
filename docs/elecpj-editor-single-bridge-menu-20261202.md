# 실제 다리 우클릭과 개별 품질 — WB04-E1599

cpppj `UberGump.cpp`(44e79e4dcee7f1ccf80dd601468a740628e3255d)의 일반 입력0x02000125/126/127과 같은 실제 Session의 `SetBridgeQuality`를 연결했다. 품질은 명령 ID의 고정0/1/2이며 대상은 사건 y의 DWORD SID다. 현재 선택으로 바꾸지 않고 release는 소비만 한다. 기존 Guide/Gump 우선 경계도 유지한다.

공유 `CampaignUserInput`은 웹의 우클릭 SID 반환/미연결 편집 진단을 유지하면서 명시 호스트가 실제 편집 메뉴를 열고 사건을 소비할 수 있게 했다. Electron은 같은 World/HUD 수명을 확인하고 실제 다리의 기존 `ClientObjectMenuOpen`/가상422000 작성기·같은 Fancy/MenuGump/Form을 사용한다. 별도 HTML/근사 메뉴나 대체 선택을 만들지 않는다. 다리 외 편집 객체 메뉴는 아직 선택된 미연결 경계로 남긴다.

제품 집중1/1(12.504초, `elecpj/out/e1599-object-first.log`)은 실제 지도 픽셀 hit으로 찾은 자기 다리의 우클릭 입력·세 품질 항목의 원본 명령/보관 SID/활성 상태를 확인했다. 메뉴 반납과 실제 선택 초기화 뒤에도 y의 같은 다리만 Hard/Cracked/Normal로 변경했다. 비대상 실제 다리 프레임·World/loaded·State4·Fort 파일을 보존했고 release는 무동작이었다. 순수 개별 변경의 원본240관측은 E1597의 기존 전체390관측 검사에 계속 포함된다.

웹 입력 집중3/3(0.253초, `extracted/webpj-e1599-right-first.log`)은 기본 SID 반환·편집 장치 부재의 이전 진단·명시 호스트 한 번 전달/외부 이중 열기 방지·정지/뗌·기존 선택 모드 취소를 확인했다. 양쪽 lint를 통과했다. 양쪽 운영 빌드·최종 Electron lint·대응표210행/경계57파일도 통과했다. 웹 번들은5,910,721바이트이고 Electron 번들은6,101,527바이트다.

실제 Electron 창 `elecpj/out/e1599-live-single/report.json`에서 픽셀 hit으로 찾은 SID16336 다리를 매번 우클릭하고 Set as Hard/Cracked/Normal을 마우스로 선택했다. 메뉴의 세 활성 명령과 같은 보관 SID를 확인했고 프레임28/27/26·수명0/32/0·나머지896다리 프레임 보존·같은 World/loaded·State4/next0·Fort 파일 불변을 관측했다. 자연 프레임은217/271/324였다. 메뉴/Hard PNG의 실제 원본 장식·세 항목·다리 외관 변경도 육안 확인했다. 페이지/console 오류0·요청366개/외부HTTP0이고 렌더러 Node API는 undefined다. HJOW-Athlon의 AGENTS 창 실행 예외를 적용했으며 원본 실행 파일은 실행하지 않았다.

Node26 웹 관련17/17(201.203초, `extracted/webpj-e1599-related.log`)은 원본 파생 메뉴1,024관측·메뉴 열기788관측·실제 Client 객체 메뉴·웹 기본 우클릭·배포 분리와 번들 바이트 일치를 통과했다. Electron 전체334/334(283.924초, `elecpj/out/e1599-electron-tests.log`)도 통과했다. Node22 관련25/25(303.720초, `elecpj/out/e1599-node22-related.log`)도 통과했다. 모든 확정 검사 fail/cancel/skip0이며 다음 정기 웹 전체는E1600 Node26→Node22다. 웹 우클릭 계약 검사1개가 추가되어 다음 웹 전체 예상 수는7,122개다. 다른 편집 객체 메뉴·owner/명령과 이동/배치·섬 UI는 후속이다.
