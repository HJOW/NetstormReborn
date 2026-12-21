# 메타 번개의 현재 참가자 부모 조회(E2838)

EL-CP1512-1을 완료했다. 공유 Netstorm의 메타 번개 건너뛰기를 없애고 플랫폼의 현재 참가자 객체 조회를 사용한다. Electron ClientChallengeGlobals의 `participantObject`는 현재 CS 참가자의 +0xb8 DWORD를 매번 읽으며, 카메라도 같은 조회를 사용한다. 일반 전투의 Player+0x9c 부모·TYPE55/flags0x10 부착·팔레트/시계 수명은 그대로다. 웹에는 Electron 구조나 전용 import를 추가하지 않았다.

수정 전 실제 Native Host/Kernel/Pool 장면은 번개가 생기지 않아 실패했다(0≠1). 수정 후 부모 변경, 실제 Form 부착, 명시 정리, 실제 부모 프로세스 삭제에 따른 자식 반납, 부모0·상위 비트가 있는 잘못된 SID 거부, 일반 Player 경로가 통과했다. 별도 검사에서 current CS 교체·옛 CS 재선택·전체 DWORD·참가자40칸 경계·최종 반납을 확인했다. 기존 카메라/CS까지 Node26과 Node22 각각8/8, 기존 웹 번개/팔레트16/16이다.

실제 창은 HJOW-Athlon에서 `NETSTORM_USER_DATA`를 새 결과 폴더 아래로 격리했다. 멀티 Fort에서 원래 로컬 LAN 하강 결과인 next19/-1만 시험 입력으로 준비하고, 제품 검색·내장 서버·로그인·phase33 진입을 기다렸다. 환영 창을 실제 단추로 닫고 채팅 키 입력으로 `.flash 64`를 제출했다. 원래 번개 메서드를 그대로 실행한 직후 읽기만 하는 관찰 래퍼로 짧은 효과를 기록했다. 부모14는 현재 참가자의 실제 객체와 같고 PID1/Form18/TYPE55가 생성됐다. 자연 종료 뒤 Kernel/PID 목록0·Form 반납, 오류0·외부 HTTP0·앱 종료0이다. 전투 시작·공격·포획·승리 시험은 하지 않았다. 창 모드의 팔레트 미변경은 기존 규칙이며 전체화면 시각 효과를 이 결과로 대신하지 않는다.

CPP1512 `efbaeacf4`와 ClientChallengeGlobals 기존 base의 차이가 조회 메서드2줄뿐임을 대조해 해당 행 base를 갱신했다. ClientMain에는 다른 미소비 변경이 있으므로 기존 base와 상태를 유지하고 이번 결선만 기록했다. 양쪽 lint/production build, 웹 번들·대응표·분리12/12, Electron host/map5/5·경계/대응표가 통과했다. 번들은6,170,886바이트이고 경계56파일·직접 throw28곳/15파일은 그대로다.

원시 로그는 `extracted/elecpj-meta-thunder-2838-{before,focused,node22,build,runtime}.log`와 `extracted/webpj-meta-thunder-2838-{focused,gates}.log`, 실제 창 보고/화면은 `extracted/elecpj-meta-thunder-2838-runtime/`에 있다. [집계](elecpj-meta-thunder-2838-20261221.json). 새 ZIP 확인은 최근 CPP 배포 묶음의 후속으로 남긴다.

비회귀1단위 뒤 차수는 Electron1/3·Node26 4/4·Node22 6/8이다. 다음은 Node26 전체 회귀다.
