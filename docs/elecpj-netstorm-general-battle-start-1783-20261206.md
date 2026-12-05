# E1783 제품 일반 World/State7~8 준비 API

EL-9e1c2d2b2b를 준비 API(b2b1)와 일반 대기/중단·HUD 완료/메뉴 Start 공개(b2b2)로 나눠 전자를 완료한다. 메뉴의 기존 미완료 Start를 아직 자동 실행하지 않는다. 이번 API는 실제 현재 next7/예약된 대기실 요청에서 전체 정리·같은 장기 Client/보호 파일·새 GameWorld·전송 공장·OS 준비/State8을 연결한다.

## 실제 연결

CPP UberLan/RawCampaignSessionLogin의 앞단·공통 Begin·일반 후반, ClientCampaignTransport와 CampaignClientServices를 기준으로 E1765~E1782의 검증된 부모들을 조립했다. CPP 소스/기존 fixture를 변경하지 않았다.

- 이전 일반 Fort의 실제 Native 저장/State7 캡처·World/HUD 정리·현재 블록 복원은 같은 기존 제품 앞단을 호출한다. 이후 같은 실제 Player/Core/Template/SP/난수·옵션/장부/변환표를 빌려 empty 일반 World를 생성한다. Guide/미션 Load를 만들지 않는다.
- 자기 Fort의 현재 FileSpec/Unicode 사용자 경로를 실제 Login 선택 시점에 준비하고 UTF-8 BYTE manager 이름·읽기/readonly·거부 파일 삭제를 연결한다. 원격 Fort는 같은 보호 작업 namespace와 현재 Native 경로 장치를 사용한다.
- 실제 로그인 서비스의 Renderer/Gump·팔레트·현재 시계/입력·MessageBoard·채팅/동맹과 E1781 File writer를 구성한다. File은 생성만으로 열지 않는다. 대기 창/Abort·완료 HUD/메뉴 자동 Start 소비는 아직 다음 공개 부모의 범위다.
- 같은 게시 World를 보호 채널 준비 뒤 재확인하고 실제 Client 공장을 사용한다. 실제 coordinator는 Client가 최종 OS 반납까지 보유한다. Session은 같은 전체 World를 Runtime owner로 대여한다.
- 일반 모듈/커서가 준비되면 OS 완료를 기다리기 전에 같은 Renderer/Gump 표시 효과를 연결한다. 정상 State8만 공통 상태 부모가 phase8/next9로 확정한다. 실패 전 World/Zone/known과 상태 접두는 되돌리거나 성공으로 바꾸지 않는다.
- 준비 API 재진입과 준비 중 전체 Client 반납은 실제 같은 대여로 거부한다. 준비가 끝난 새 World도 기존 전체 State 정리/Session 반납을 사용하고 최종 coordinator/TCP 종료는 Client가 기다린다.

`battle.startLan`은 실제 제품 준비 API이며 메뉴 Poll에는 아직 등록하지 않았다. 기존 편집 커서는 같은 표시 함수의 기본 complete=true 경로를 사용하고, 일반 준비의 complete=false는 게임 송신/선택 효과를 완료 전에 공개하지 않는다. 실제 Ready/생산 HUD/입력·대기 창/중단·첫 전투 프레임은 b2b2에서 연결/검증한다. MOD 전투 정책은 EL-9e1d, 실제 개발/배포 두 앱 Start는 c3/e에서 마감한다.

## 검증과 교정

실제 메뉴 Connect0/State6·이름 입력과 실제 검증 관리자의 빈 MOD 구성, 실제 MessageChannel/main TCP 대기실의 solo Host/Start/Poll에서 예약된 소유 Zone/next7을 사용했다. Player/Ready/성공 상태를 시험이 직접 쓰지 않았다. 일반 준비 뒤 상태8/다음9·known0·연결 대기·동일 전송/장기 owner·커서와 아직 비공개인 입력/HUD를 확인했다. 실제 게임 포트 점유 실패는 phase6/current7·미소비 요청/부분 World와 이전 known을 보존했다. next7 없는 호출은 기존 Fort/Player/모든 상태를 보존했다.

처음 포트 실패 검사에서 준비된 커서의 Renderer/Gump 효과를 OS 대기 뒤에 연결해 정리 시 화면 dirty 장치가 없던 결함을 발견했다. 커서가 만들어진 즉시 finally에서 표시 효과를 연결하도록 교정했다. 다음 실패는 시험이 Serve 실패 전 known을0으로 가정한 문제였다. 원문 BeginGeneral의 known0 쓰기는 Serve 이후이므로 실제 기존 값을 보존하도록 기대를 수정했다. 실패 로그는 자기 out에 보존했다.

- 최종 집중3 포함 관련32/32: 9.6386098초. CPP Session 준비18사례·State8 실제 TCP/반납과 기존 App/host를 포함했다.
- Client/편집 관련41/41: 15.5141287초. 웹 분리/상태 비동기/Client 서비스27/27: 2.0220139초. 양쪽 테스트는 순차 실행했다.
- 전체 Electron lint 통과. renderer 빌드38.212초·6,811,301BYTE, host 빌드10.118초 통과. 공유 WWW/웹 번들 입력은 변경하지 않았다.
- 정기 Electron 전체1,475/1,475: 401.9250574초. 실패·취소·미실행·todo0이다. 다음 Electron E1786·웹 Node26/22 E1784다. 대응표212행 port104/adapt25/partial8/todo62/skip12/-1·경계57파일/직접 throw29곳·15파일도 통과했다.

이번 검사는 게임 Run/실제 창·공격/포획/희생/승리를 실행하지 않았다. 원본/CD·기존 사용자 파일을 수정하지 않고 시험 전용 사용자 루트/OS 포트만 사용했다. 전체 일반 전투 시작 완료·실제 파일 저장/재접속 성공으로 합산하지 않는다.
