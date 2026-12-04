# E1714 — Client 연결 소유자와 메타 출처 장부 (완료)

EL-9b5d3의 선행 부분을 분리한 EL-9b5d3a다. 실제 게임 Client는 공유 Player/Core/연결표를 이미 보유하지만, 그 연결표에 실소켓 지연·실행 장부와 Meta/Composite의 출처 경로가 없었다. 이 단위는 같은 물리를 확장하는 Electron `ClientLanConnectionGlobals`와 기존 `ClientPacketSources`의 Meta/Composite 공개·해석·최종 정리를 연결한다. 자연 앱 생성/재초기화·보호 MessagePort/Runtime 생성과 실제 창은 EL-9b5d3b(E1715 이후)에 남긴다. `LocalTcpTransport`를 아직 port로 올리지 않는다.

## 구현

`ClientConnectionGlobals.cpp` 기준은 `9580902335535eccdfbb32b25b04b32f8f108d2a`, `ClientPacketSources.cpp`는 `50a5a1845edc01699ee215001405e8404d43f92a`다. 새 Electron 연결 소유자는 공유 ClientConnectionGlobals를 상속해 같은22/22/32 표·local의 실제 동기화 DWORD를 빌린다. 실행 장부는 최초 구성하고, 지연 분포는 첫 조회 때만 만든다. 조회·World 교체·최종 종료로 누계/분포/시계/CRT를 초기화하거나 복제하지 않는다. 생성·조회는 소켓을 열거나 난수를 소비하지 않는다. 실제 앱의 같은 프레임 시계/CRT callback 연결은 b에서 한다.

출처 장부는 실제 Editor·MetaConnectionRuntime·ElectronCompositeMissionTransport만 공개한다. sender·phase·숫자ID로 출처를 추측하지 않는다. 같은 Node가 Meta에서 Composite로 인계되면 가장 최근 실제 coordinator를 선택하고, 이전 weak 배송값은 원래 Meta/TCP/UDP/lifetime/device를 보존한다. 경로에는 WeakRef와 종류만 저장해 Source를 closure로 강하게 보유하지 않는다. 기존 Editor 경로와 만료 GC·중복 공개·실패 후 재시도 동작도 유지한다.

최종 `shutdownDevices()`는 같은 출처들을 동기 호출 동안 보유하고 원래 Node 정리를 먼저 실행한 뒤 Meta TCP CloseAll/UDP Close, Composite CloseRoom, Editor CloseListener를 공개 순서대로 실행한다. 같은 실제 소켓을 공유하는 Meta/Composite의 각 경로별 호출도 생략하지 않는다. Node 배송 중 정리 거부/예외가 나면 경로를 지우지 않는다. 이 동기 입구는 원문 종료 순서이며 OS 완료는 실제 source.dispose에서 기다린다. 자연 앱 quit/destroy의 완료 대기 연결도 b에 남는다. C++ shared_ptr device pin의 보유는 JS 실제 참조/GC가 맡으며 빈 명목 owner나 World 사본을 만들지 않는다.

## 검증

실제 MSVC19.52 x64 Release console로 공개 API5행을 수집했다. 같은 장부/분포/Source의 동일성, 새 Client의 별도 장부, lag2 분포, 공개 전 실패/공개 뒤 동일 Composite·weak 배송, 원래 Node 최종 정리 뒤 같은 장부/분포를 대조했다. TSV SHA-256은 `3c6956fd157b6c52fa11c555040504ed4cfd5454fb3e6bd1e5161fc2d5afc869`이며 JSON에 두 CPP 소스·도구·기존 Release 라이브러리 해시가 있다. InternalMission 내부 끝만 사용해 CPP console은 OS TCP/UDP나 게임 창을 열지 않았다. 제품 CPP/원본/CD는 수정하지 않았다.

관련49/49(2.741643초), 실패·취소·미실행0을 통과했다. 새3개 검사와 기존 집중 묶음14개를 포함한다. 실제 Node MessageChannel→제품 main TCP 장치로 열린10의 Meta/Composite 출처, 원래 weak 배송값, 숫자만 같은 거짓 Node의 거부, 배송 중 종료 거부 뒤 경로 보존, Node close/release→두 경로 listener 정리→경로 반납, 실제 peer EOF와 세대 종료 기록을 확인했다. 기존 Root 수신/사용자 파일·TCP9/UDP12 인계·Editor weak/실제 GC 검사는 그대로 통과했다. lint도 통과했다. 관련 로그는 Git 제외 `elecpj/out/e1714-related-final.log`다.

초기 검사 한 건은 cleanup의 동기화 칸을 잘못된 속성명으로 읽어 실패해 실제 `synchronization.value` 접근자로 고쳤다. CPP 관측 도구의 혼합 auto 선언 컴파일 오류와 내부 listener 앞 로그인 수신기 미등록도 도구에서 교정했다. 실제 오류를 catch한 결과 원문 초기화 계약 거부였으며 TCP 충돌이 아니었다. CPP/JS 관측 모두 실제 등록 순서를 맞췄다. 다른 채팅의 DN 변경/프로세스를 보존했고, Node TCP 시험은 OS 임시 포트를 사용했다.

정기 Electron 전체 E1712~E1714는849/849(440.525454초), 실패·취소·미실행0으로 통과했다. 다음 Electron 전체는 E1717이다. 대응표210행은 port88·adapt22·partial6·todo81·skip12·−1이고 원천 일치/웹 경계57파일·직접 throw29곳·15파일을 확인했다. 웹 분리2/2·최종 lint·제품/host 빌드도 통과했다. Electron 제품 번들은6,278,196BYTE이고 WWW 번들은 기존5,917,430BYTE 그대로다. 최신 웹은 E1712 Node26→Node22 각7,143이며 다음 웹은 E1716 Node26이다. WWW 제품 코드/번들은 이 단위에서 바꾸지 않았다.
