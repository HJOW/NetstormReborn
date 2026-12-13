# E2238 — 같은 실행의 초기 State 할당 입력 관측

E2237의 다음 차이는 Host1726 Native2Ah 송신1357BYTE의 State8곳이었다. 기존 `CurrentAllocationBytes.h`는 현재 malloc 내용을 복사하고 웹의 판정된 적응 모듈은 새0할당을 그대로 입력으로 둔다. 결과 패킷을 역으로 초기 상태에 대입하지 않도록, 초기화 전 실제 할당 입력을 독립 관측하는 선택 사항을 검사 실행본에 추가했다. cpppj 제품 소스/원본/CD/기존 fixture는 변경하지 않았다.

새 CMake 옵션 `LAN_SCENE_RECORD_STATE_ALLOCATION`은 기본OFF이고 같은 CRT/시각/프레임 관측을 요구한다. 기존 `CampaignClientServices` 검사 사본의 State 입력 공급과 새 `NativeFortSnapshot` 사본의 Native State 초기화에서만 실제 현재 할당 함수를 한 번 호출하고 반환 직후28BYTE를 기록한다. Native의 슬롯과 Session의 미지정 슬롯을 site0/1로 구분한다. 기록기는 시계·난수·State를 진행하지 않고 기존 시각 소비 위치/현재 프레임을 읽으며 실제 할당 뒤 CRT/Win32 오류를 보존한다. 기존 파일 덮기/사용자 격리 누락/호출 폭·슬롯 오류를 거부하고 정상 종료 표지를 쓴다.

HJOW-Athlon 예외 호스트에서 `extracted/e2238-state-allocation-vs18`을 새로 빌드하고 `extracted/e2238-state-allocation-scene`의 격리 사용자 루트로 실제 세 창을 실행했다. 실행본 SHA-256은726bbfbb3eebdbb1326a473c528f065ed5b8ca9366bed804c52b11e6e6682dcb다. 실제 이름 입력/로비/Start·세 Ready·자연 대기6.5854789초·각976BYTE 저장/종료0을 확인했다. 원본 초기 후보 설정 전후 불변 관측도 세 역할 모두true다. 공격/포획·희생/승리/편집 배치는 하지 않았다. 포트는62261~62264였다.

같은 실행의 부팅 원문/시각/프레임/소켓/CRT·입력 동작/전체 Session·저장을 새 fixture `cpp-lan-socket-input-e2238`에 보존했다. 본문41파일/1,589,274바이트와 manifest다. 실제 소켓 행은Host4925/Peer3347/Remote1663, CRT는60/45/59다. 첫 Native14는Host1722/Peer983/Remote149, begin은1734/989/193, settled는2240/1519/788이다. 세 실제 State 할당 관측은 모두Frame5/phase0의 Session site1이며 각 한 건이다. Native site0은 검사 사본으로 연결/빌드했지만 이번 실제 실행에서 호출되지 않았다.

각28BYTE에는 파일명/UTF-16 경로 조각 같은 실제 힙 내용이 있다. Host의 게임 시각 소비 위치787557361, Peer704148427, Remote592365060을 그대로 보존했다. 이 값들은 E2233 실행에 섞지 않는다. 새 관측은 최종 Fort/저장/전송 결과를 초기 입력으로 재사용하지 않는다.

판독기는 정상 마감·순번/정수·28BYTE 폭·호출자/슬롯·원시 해시·같은 시각 파일/프레임 위치를 검사한다. 공급원은 같은 위치/호출자/슬롯/출력 폭에서만 실제 입력을 복사하고 실패 시 출력·소비 위치를 보존한다. 외부 표/peek 변조와 옛 fixture의 없는 자료 합성을 막는다. C++ 수집 완료와 기록 공급원 검증이며 실제 앱에 이 공급원을 연결한 재생은 다음 단위다. 기존 E2233 앱 접두8,433경계의 범위도 그대로 구분한다.

Node26/22 관련 각21/21(1,849.6291ms / 2,727.5388ms), 새 집중 포함12/12(3,783.5032ms), Python 구문·양쪽 lint·Electron228행/공유 경계56파일·직접 throw28곳이 통과했다. 제품 웹/렌더러 소스는 바꾸지 않아 번들은 E2237과 같다. 예정 Electron 전체3,442/3,442(296,363.0532ms)·실패/취소/skip/todo0을 통과했다. 주기는 Electron0/3·웹 Node26 1/4·Node22 3/8이며 다음3단위 뒤 Electron/웹 Node26,5단위 뒤 웹 Node22 전체다.
