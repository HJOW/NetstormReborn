# E1713 — MetaConnectionRuntime의 Root 접속 (완료)

EL-9b7b3의 범위는 World 없는 같은 Client의 TCP10/11·UDP12 owner, Connect·18BYTE Root 로그인(16h)·Pump·SharedNetwork와 Root0Fh 고정 수신이다. 기준은 `cpppj/src/client/MetaConnectionRuntime.cpp` 커밋 `9580902335535eccdfbb32b25b04b32f8f108d2a`이며 주소/응답·서버 목록은 E1711·E1712의 기준을 잇는다. 생성자는 초기화된 실제 Player와 전역87BYTE 옵션 및 전체 UI callback을 보유하되 소켓을 열지 않는다. 현재 장기 Client의 시계·실행 장부·패킷 지연·기록·Registry·등록표를 두 owner가 공유한다.

Connect는 원문의80BYTE endpoint 해석 뒤 실제 TCP10 또는11로 접속한다. 기존10의 재사용은 입력 재검증보다 앞선 원문 순서이며 새11의 공인 주소는 기존 LAN 정책에서 거부된다. Root 요청은 현재 선택 서버 subscriber·현재 subscriber·현재 Core/TYPE 기술 가중치를 같은 scratch에 쓰고 실제16h observer가18BYTE로 확정한다. Core가 없으면 실패하며 성공값·Ready·playerKnown·server 비트를 만들지 않는다. Pump는 TCP flush→TCP Poll→UDP Poll이고 재진입을 거부한다. SharedNetwork는 같은 두 owner와 Runtime 수명만 넘기며 Composite의 메타 출처는 실제 Runtime 인스턴스와 같은 네트워크여야 한다.

Root 고정 F는 장기 Client만 캡처한다. 수신 sender·nullable 연결·World/Meta 존재·phase·known을 자격 검사로 추가하지 않는다. 현재 버전 옵션·현재 Tell·현재 존/refresh/선택 서버 목록을 조회하고 보호 host 저장을 호출한다. 10.71 minor 차이는 로그만 남긴다. major 차이 거부 뒤에는 World/파일을 요구하지 않는다. 최종 Client 반납은 실제 OS 요청 완료까지 기다리고 자기 TCP/UDP만 닫는다. 수신 callback·동기 송신 observer·등록표 대여가 복귀하기 전 최종 반납을 거부한다. World 인계에서는 전체 Runtime을 폐기하지 않는다.

## compact 응답의 지연 큐 통합 오류

내장 Root가 보내는10.71 compact 응답을 일반 지연 큐가 복제할 때 observer1이47BYTE 존 형식으로 길이를 다시 계산했다. 실제 C++ 공개 API console로 같은25BYTE 입력을 실행해 선언 길이가69로 변한 뒤 물리 초과 예외가 나고 receiver가 호출되지 않는 것을 재현했다. 관측 한 행은 `compact-delay 25 69 1 0 2 0 0 0`이며 TSV SHA-256은 `8c41aa9ef19186ba030c777b905850bdfed018f59cd028871b73e74f3137e635`다. JSON에 실제 CPP 두 소스·MSVC19.52 x64 Release 라이브러리·도구 해시가 있다. 기존 CPP 제품 소스는 수정하지 않았다.

Client에 등록하는 observer에서만 물리 길이와 선언 길이가 정확히 같고 기존 strict compact10.71 판정도 통과한 완성 응답의 길이를 보존한다. 지연·실제 receiver·FIFO를 생략하지 않는다. 기존 raw observer는 E1711 원문 동작 그대로이며 넓은78BYTE 송신 scratch는 여전히69BYTE로 확정한다. 같은 입력의 실제 지연 배송·수신 효과·사용자 파일 저장과 넓은 scratch 경계를 검사했다. CPP/DN 교차 접속 시 원문 측 compact 지연 문제는 EL-9f/g의 추가 확인으로 남는다.

## 검증

- 집중5와 관련62/62(5.159613초), 실패·취소·미실행0을 통과했다. 실제 MessageChannel→제품 main 소켓 장치→TCP peer의18BYTE 요청, 실제 내부 Root worker 응답/파일, 동일 Runtime→Composite 인계, callback 반납 관문·접속 중 최종 반납을 포함한다. lint·대응표 검사3/3·210행 원천 일치·웹 경계57파일/직접 throw29곳·15파일도 통과했다. 로그는 Git 제외 `elecpj/out/e1713-related-final.log`다.
- 개발판 두 앱 `elecpj/out/e1713-meta-development-final/report.json`: `ok:true`, Root TCP57937/UDP62081. 새 x64 배포판 두 앱 `elecpj/out/e1713-meta-packaged/report.json`: `ok:true`, TCP58417/UDP50069. 매 실행 독립 사용자 루트를 사용하고 기존 원본 목록의 BYTE·옵션 파일 보존을 확인했다. 두 앱 각각 TCP10 로그인과 TCP11 refresh의 Root 응답2회·목록 저장·존 refresh2회, 생성2/종료2·10 재생성 없음, 원래 Player 전체/server 비트 보존·known0을 확인했다. 두 실행 모두 각 앱 종료 코드0·서버 TCP 반납·pageerror0이며 renderer의 process/require는 undefined, LAN API는 open 하나다. 배포판 메인 메뉴 캡처도 확인했다.
- 새 패키지는 `elecpj/out/e1713-meta-package/build-SInIlD/Netstorm-win32-x64/Netstorm.exe`이며 패키징/자산·아이콘·외장 원본 목록 검사를 통과했다. 실행과 무거운 전체 회귀는 순차였다. WWW 코드/번들은 바꾸지 않았다. E1712 정기 웹 Node26→Node22 각7,143 이후 다음 웹은 E1716 Node26, 다음 Electron 전체는 E1714다.

첫 창 시험은 조회용 TCP10이 계속 살아 있어야 한다는 잘못된 기대 때문에 실패했다. CPP/이식 RootDirectory 모두 음수 pending 조회는 응답 후 연결을 닫으므로, 실제 생성·응답·정상 종료 횟수와 재생성 여부로 검사를 교정했다. 초기 Node 검사에서도 Player의 초기 known은 숫자0이고 server 기본값은 true임을 확인해 원래 값을 캡처해 비교했다. 제품 상태를 강제로 바꾸지 않았다. 이 실패들은 TCP 점유 충돌이 아니며 다른 채팅의 DN 프로세스를 종료하지 않았다. 성공 실행은 OS가 고른 임시 포트를 사용했고 공인 서버 접속이나 실제 전투는 하지 않았다.

## 남은 경계

앱 창 검사는 제품 main/preload/내부 Root와 실제 Chromium에서 같은 표준 Client 부품으로 구성한 World 없는 검사 Client를 사용한다. 자연 게임 Client 생성·수명에 Runtime을 연결하는 EL-9b5d3, LAN 화면/로비 EL-9c는 아직 남았다. Run 상태 기계·ChallengeLogin·연결된 메타 장면·참가자/항해·전투 전환은 EL-9d/e에서 연결한다. 이 때문에 `MetaConnectionRuntime.cpp`는 partial이며 전체 파일 port 또는 게임 화면에서의 LAN 플레이 완료로 표시하지 않는다. 대응표210행은 port88·adapt22·partial6·todo81·skip12·−1이다.
