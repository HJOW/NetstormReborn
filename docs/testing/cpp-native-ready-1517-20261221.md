# 네이티브 메타 준비 승인과 State7 진입 (1517)

HJOW-Athlon에서 실제 R.exe와 두 Netstorm.exe를 실행했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. **준비 버튼과 전투 시작 통지는 확인했지만, State7의 Core 선택 불일치로 양쪽이 종료1이다. NB12는 아직 미판정이다.**

## 관측과 시험 설정

`RawMenuControls::Report`에 읽기 전용 `raw_nsinfo_control`을 추가했다. 값은 탭 순서대로 플레이어 Gump 토큰, 참가자 번호, CS 참가자 유효 여부, 참가자 +0x64 flags DWORD, 종류(`ready`/`start`), 자식 토큰, serial, 절대 left/top/right/bottom, 조상을 포함한 표시 가능 여부, 자식 flags, 준비 버튼 value다. CS가 없거나 슬롯0이면 참가자 바이트를 읽지 않는다. 준비 승인·UI 상태·입력을 변경하지 않는다.

최초 `run`에서 호스트와 봇 모두 준비 bit2가 켜졌다. 호스트 flags는0x2007이고 봇은3이었다. Start Battle의 표시 조건인 원격 승인0x2000이 없었다. 버튼 위치 문제로 판정하지 않는다. 실제 경계는 호스트 준비(3,35)~(19,50), 봇 자기 준비(3,71)~(19,86), 호스트 Start Battle(50,54)~(126,74)였다.

원본 `extracted/refined/originals/Netstorm.c`의 State29/33은 `DAT_005318e8`을 Listen과 master Connect 양쪽에 사용한다(현재 파일146247·146309·146315행). 복원 `NativeMetaConnectedState.cpp`도 같다. 같은 PC 시험에서 리스너 충돌을 피하려고 처음부터 서로 다른 포트를 지정하면 봇은 호스트 포트가 아니라 자기 포트에 접속한다. 이는 원본의 공통 포트 전제를 만족하지 못한 시험 설정이었다.

봇은 별도 포트로 State29 Listen을 마친 다음, 링 참가 전에 실제 HTML `Config,gameServerPort=...` 명령으로 접속 대상 포트를 호스트와 맞추도록 도구를 교정했다. `LocalTcpTransport::Listen`은 기존 리스너가 있으면 재바인드하지 않으므로 별도 리스너는 유지된다. 실제 `raw_network_options`로 현재 포트 변경을 확인했다. 앞선 `aligned`의 `Set`은 등록된 명령명이 아니어서 값이 변하지 않았으며 실패 원시를 보존했다. 새로운 설정은 한 PC의 기존 master 연결 시험용이고 서버 인수/서로 다른 두 PC의 검증으로 확대하지 않는다.

## 결과와 다음 단계

`tools/cpp_lan_typing_probe.py`의 `config-aligned` 실행은 활성 Console과 `BATTLE :nativepending` 입력을 확보한 뒤 양쪽 State33→State7까지 진행했다. 양쪽 모두 `준비된 Editor/LAN/메타의 실제 cleanup/prefix Core 선택 불일치`를 던져 정상 전투 로그인14/PlayerKnown까지 도달하지 못했다. 최종 보고가 없고 양쪽 프로세스 종료1, 도구 종료1이다. 이 오류를 채팅 입력에 의한 NB12 재현으로 단정하지 않는다. 다음은 `RawCampaignSession.cpp`의 준비된 GeneralBattle Core 선택·메타 이탈 순서를 원문과 대조하고, 채팅 없는 대조 실행과 입력 유지 실행을 비교하는 것이다. 관문 완화·승인 bit/ACK 합성은 하지 않았다.

Release `NetstormCpp`·`NetstormRoot`·`netstorm_menu_session_tests` 빌드는 종료0, 메뉴 집중256/256·실패체크0·종료0이다. 최초 `run`과 잘못된 명령 `aligned`는 Client 양쪽 종료0이지만 실제 전투 미진입이라 도구 종료1이었다. 전체 CTest는 반복하지 않았고1514의77실패 기준을 유지한다.

모든 게임/서버는 `NETSTORM_USER_DATA`를 각 `extracted/cpp-native-ready-1517/` 하위로 격리했다. 원본·기존 fixture 등2,817파일의 SHA-256과 실제 사용자 저장 폴더(파일0·빈 폴더2)는1514 장부와 동일하다. 서버는 도구가 시작한 PID만 종료했다. 사제 포획/희생·특정 적 공격·승리는 시험하지 않았다.

제품 Netstorm.exe SHA-256은 `d9883e7d9d4825b05b580eb89873935a4766253ea591dc8bea0a90691a6a8b76`, R.exe는 `82e5fc865517d00dc32741e34914190228d0b1689d807ef45f695d9af66769d5`다. 제품 변경은 읽기 전용 보고뿐이다. 저장/진행/fort/english/패킷 형식 변경이나 공통 복원 결함 수정은 없으므로 DN/WB/EL 포팅 대상은 없고 NB12의 EL 선행 조건은 유지한다.

[결과 JSON](cpp-native-ready-1517-20261221-results.json)·로컬 원시44항목: `extracted/evidence/cpppj/cpp-native-ready-1517-20261221-evidence.zip`(SHA-256 `6c918de87cd26733d4f121a7a28d9fd2ba91f975da8ce6c289ccf136c895c169`)에 세 실행·보고·화면·최상위 오류 로그·빌드/검사 결과를 보존했다.

**1523 보관 위치 변경(2026-12-21 사용자 요청).** 비교 원시 압축파일은 위 `extracted/evidence/cpppj/`로 바이트 변경 없이 이동했으며 Git 추적에서 제외했다. 본 설명과 결과 JSON만 커밋한다. 압축 안의 기존 이미지·로그는 로컬에 그대로 보존하고, 새 체크아웃에는 포함되지 않는다. SHA-256·크기·로컬 경로는 결과 JSON의 `evidence`에 있다.
