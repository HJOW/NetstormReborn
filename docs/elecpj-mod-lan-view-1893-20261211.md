# E1893 — LAN MOD 고정 실행 뷰와 실제 오류 전달

2026-12-11, HJOW-Athlon. 선행 `d36c7557d`(E1892). EL-9e3c1f3a이며 비동기 종료 순서 f3b와 상위 f/g~i·실제 두 창 복구는 미완료다.

## 구현

CPP `UberGump::Mods`·`ClientMods::Snapshot`의 LAN view처럼 Electron 확장이 현재 World의 ModLanBattle만 공유 ModGameHost에 빌려준다. Guide가 없어도 실제 표시·연결 Ready·SP 초기화·MOD 합의 Ready인 같은 World에서 미션 이름 LAN과 최초 합의 seed를 공개한다. 웹에는 확장 기본값 null을 사용해 Guide 경로를 보존한다.

ModManager는 LAN 세션의 고정 패키지 사본과 오류 관찰자를 보관해 현재 설치 목록/다음 설정을 다시 읽지 않는다. 순서는 ASCII ID로 고정한다. 검증된 복구 패키지는 다음 관리 목록 적재 실패와 독립이며 Runtime 오류는 당시 전투에 먼저 기록한 다음 기존 expectedPackageText 보호로 설치 설정 저장을 시도한다. 다음 설치본의 저장 실패/교체는 기존 캡슐 오류를 해제하지 않는다.

ModLanBattle.MarkFault는 CPP처럼 ID와 normalized 원문이 모두 일치할 때만 오류를 추가한다. 오류 목록은 CPP set과 같은 ASCII 순서로 공개한다. 관리 설정의 같은 ID 교체본에서 난 오류가 이전 고정 전투에 섞이지 않는다.

## 검증

- 집중51/51·54,401.0429ms: 실제 일반 World Ready/Guide 부재/호스트 확장의 고정 패키지·seed 조회, 실제 Runtime 오류와 메인 IPC FILE metadata 갱신·Native 불변, 관리 적재/저장 실패의 독립성, 기존 웹 미션 MOD 사건/시계/반납.
- 연관118/118·33,995.7547ms: 웹 MOD 계약/패키지/수학/저장/Worker·LAN 입장/재접속/lease.
- Node22 v22.23.3 집중24/24·653.458ms. 양쪽 lint/build 통과. 웹6,076,195바이트·Electron7,510,059바이트. 웹 번들 신선도1/1·92,055.0413ms. 대응표 웹1,160/오류0·Electron226/원천 일치, 공유 경계56파일·직접 throw28곳/14파일 유지.
- HUD 교정 뒤 실제 일반 시작/재접속28/28·57,636.6837ms. 정기 전체는 Electron E1892의3,147·웹 Node26 E1890/Node22 E1891의7,209를 유지하고 다음 차례는 Electron E1895·Node26 E1894·Node22 E1899다.

이번 단위는 실제 실행 소비자까지다. CPP의 동기 End와 달리 Worker의 비동기 sessionEnd 완료/오류 보존을 lease/전투 반납 앞에 놓는 순서는 f3b에서 별도로 검증한다. 상위 f는 아직 완료로 표시하지 않는다.

## 실물에서 발견한 선행 HUD 오류

첫 실물은 LAN 시작의 State7에서 반복 RangeError로 Ready에 도달하지 못했다(`extracted/elecpj-mod-lan-view-runtime-1893/report.json`). 추가 독립 진단에서 논리1024×768·State7·연결 중인 실제 World와 미니맵 y405/80×363을 확인했다. 화면 크기 관찰에는768→480 변경이 없었다. CPP `UberRootGump::Construct`와 같은 임시 divider y400이 새 HUD에서 그대로 남고, `HudDock`의 실제 slave 배치가 하단을768까지 늘리며 `ClampMinimapAttachment`가 cropY=-235를 만든 결과였다. 원시 bitmap reader를 완화하거나 가짜 BYTE를 공급하지 않는다.

Electron 제품 일반 World 생성 뒤 첫 OS await 전에 기존 `dockForWorld`/미니맵 refresh로 도킹 기하를 먼저 완성한다. World·입력·생산·미니맵의 실제 Session 대여는 종전 Ready 완료 위치를 유지한다. 추가 집중은 준비 중 미니맵75높이/현재 화면 하단과 실제 메뉴 렌더, Ready 거짓·생산 미대여를 확인한다. 최종 빌드 창 재검증을 통과했으며 실패/진단 실행은 성공으로 세지 않는다. 진단용 크기 setter는 최종 시험 도구에서 제거했다.

## 최종 실제 창

`extracted/elecpj-mod-lan-view-confirmed-1893/report.json`: 독립 사용자 홈·실제 표시 창에서 Multiplayer/이름/Connect/Host/Start의 제품 입력과 실제 TCP/Login/Ready를 진행했다. Guide 없이 known1, 전투 ID1792903813·seed1084846042, 격리 Worker의 lan-start:LAN·tick1~3 로그 뒤 의도한 tick 오류를 확인했다. 캡슐 구성 SHA-256은29ad5667eb1a3022614fb2101de39055bf091eeee88fa59516fd5f43247f9676이며 경로/구성/seed와 Native976바이트·실제 mtime이 불변인 채 test.lan-view 오류만 추가됐다.

현재 전투 도중 같은 ID의2.0 패키지를 명시 교체·활성화했어도 고정1.0 VM이 계속 실행됐고, 기존 원문의 오류는 새2.0 설치본을 비활성화하지 않았다. wrong-next-package 로그 없음·페이지/콘솔 오류0·외부 HTTP(S)0·renderer process/require 미노출, 실제 OS 종료0·542.821ms. 앞선 최종 실행도 종료0·832.643ms였고 mtime 확인을 추가한 위 실행을 최종 근거로 사용한다. 승리·전투 입력 성공·World Ready를 직접 주입하지 않았다. 사제 포획/희생·공격/승리 재현은 수행하지 않았다.
