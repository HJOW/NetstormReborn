# 실제 SetOwner 창과 같은 선택의 소유자 변경 — WB04-E1600

cpppj `UberGump.cpp`(44e79e4dcee7f1ccf80dd601468a740628e3255d)의 SetOwner 이름→0x020000cc/일반 입력과 `ObjectOwnerCommands.cpp`(ea21e0e8a2e79db0e2ca5424bd053c65d8c8e4ad)의 원문 부모를 같은 Client 전역에 연결했다. 실제 가상 변경/추적은 `RawCampaignSession.cpp`(c7cc50ab025acaf574988e8ebceebfaff79435ed)의 SetObjectOwner/FollowObjectOwner와 같다.

원본 Tell.SetOwner의 Human Player·Computer #1~7 메뉴8개와 No Owner/Cancel 돌 단추를 그대로 사용한다. HTML 명령은 signed y에 owner 비트를 예약하고 실제 입력은 DWORD로 해석한다. Guide/Gump 뒤 같은 큐에서 기존 `dispatchObjectOwner`를 실행한다. 뗌·미허용 모드·선택0은 파일/World owner를 만들지 않으며 허용 모드의 선택0도 원문처럼 같은 Kencloud 재그리기를 증가시킨다. 선택이 있을 때만 실제 편집 Session의 가상 owner를 바꾸고, 그 뒤 현재 Editor가 참이면 보관한 같은 SID의 owner/Core를 따른다.

`session-object-owner.js`는 실제 loaded Session의 가상 변경·현재 metamap/Player·slot1/Core·원문 재그리기를 공유한다. 기존 Ctrl 좌클릭도 같은 하위를 재사용한다. 직접 owner BYTE 쓰기·가짜 World·다른 선택으로 교체·자동 저장은 추가하지 않는다. 일반 비편집 missionPost의 선택된 실제 owner Session은 계속 미연결 경계이며 이번 완료 범위에 포함하지 않는다.

제품 집중2/2(21.480초, `elecpj/out/e1600-owner-verified.log`)은 World 없는 Client의 뗌/미허용/선택0·같은 큐·재그리기와, 실제 TEST01 선택의 원문 Html 메뉴2→1→0/취소·Core·프레임/파일/World/State4 보존을 확인했다. 초기 시험은 독립 Client의 missionPost 기본이 거짓이라는 가정과 숫자1이라는 가정 때문에 실패했다. 실제 값은 boolean true였고 제품 기본값을 바꾸지 않은 채 기대 관측과 별도의 명시 모드 입력을 교정했다. 실패 로그는 보존한다.

Electron 최종 lint·renderer/host 빌드·대응표210행·경계57파일을 통과했다. Electron 번들은6,103,106바이트다. Electron 전체336/336(312.132초, `elecpj/out/e1600-electron-tests.log`)과 Node22 집중2/2(44.533초, `elecpj/out/e1600-node22-owner-focus.log`)도 통과했다. fail/cancel/skip0이다.

실제 Electron 창 최종 `elecpj/out/e1600-live-final/report.json`은 다리SID16336 일반 선택→우클릭 CHEAT Set owner→같은 원본 Html의 Cancel·Computer #1·Human Player·No Owner를 마우스로 선택했다. 실제 owner2→1→0·Core2→1→1·Template1·프레임26·같은 World/loaded·State4/next0·Fort 파일 불변을 관측했다(자연 프레임271/322/373). 페이지/console 오류0·요청366개/외부HTTP0·Node API undefined다. 선택창/owner2 PNG의 원본 배치·단추·표시 변경도 육안 확인했다.

최초 실제 창 도구는 owner2 변경 뒤 후속 프레임의 현재 선택이0으로 정리되었는데도 같은 SID 유지를 요구해 실패했다. 상태를 복원하거나 주입하지 않고 그 관측을 기록하며 매 변경 전 실제 왼쪽 클릭으로 다시 선택하도록 도구를 고쳐 재검증했다. 최종 관측 선택은0/0/16336이며 Native 입력 부모의 보관 SID 처리는 즉시 집중 검사에서 별도로 확인한다. 첫 실패 자료도 보존한다. HJOW-Athlon은 AGENTS.md 창 실행 확인 예외 호스트다. E1600 정기 웹 Node26 전체는 E1599 웹 소스/번들을 고정해 진행한다. 그 종료 후 Node22 전체도 순차 완료했고 두 검사 동안 웹 소스/번들을 변경하지 않았다. 이번 단위는 Electron 소스만 수정한다.

정기 Node26 웹 전체7,122/7,122(720.732초, `extracted/webpj-e1600-node26.log`)을 통과했다. fail/cancel/skip0이다. 그 뒤 같은 고정 소스/번들로 Node22 웹 전체7,122/7,122(878.699초, `extracted/webpj-e1600-node22.log`)도 순차 완료했다. 두 전체의 fail/cancel/skip0이며 고정을 해제했다. 다음 정기는E1604 Node26·E1608 Node26→Node22다.
