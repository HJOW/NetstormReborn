# E2269 — Native Regular 분배와 Runtime pin 반납 복원

E2268 제품 `17109203c`에서 재개했다. [중단 당시 기록](elecpj-native-regular-handoff-2269-20261214.md)의 임시 패치는 적용하지 않고, pin 수명과 Native 분배를 나누어 검증했다. 기준은 제품1465 `e2b0cf431`의 `cpppj/src/client/RawCampaignSession.cpp` `worldHooks.regular`과 `RawSurfaceStorage.cpp`의 장기 본문이다. C++ 제품 소스와 기존 fixture는 수정하지 않았다.

## 원인과 수정

사제602 초기 회복 사건에 실제 `createRuntimePin` 핸들을 공급하면 정상 반환·본문 누락·본문 예외·선택 getter 예외 모두 발급1·반납0·활성1이었다. 수정 전 네 검사 모두 실패했고 `extracted/e2269-pin-before.log`에 보존했다. 최초 검사 구성은 생성자가 남긴 실행 제외 상태 때문에 후단에 도달하지 않아, 기존 C++ 정기 fixture와 같은 생존 부모로 바로잡은 뒤 위 반납 누락을 재현했다.

`raw-surface-storage.js`의 Carrier, Dude, Attack, Ritual, Vortex, Residence, Factory, Player 사건2, Priest 고유 사건의 **9개 보유 범위**에 `try/finally`를 연결했다. 선택 함수 조회부터 호출 완료까지 전체 owner를 보유하고 `releaseRuntimePin`으로 실제 발급 핸들만 반납한다. Player는 State 읽기·BYTE 갱신·통지가 모두 끝난 뒤 반납한다. 기존 일반 강한 owner의 임의 `release`는 호출하지 않는다. 이미 반납하던 Bomb·Content·Depend 등은 유지했다.

운반·Dude/Wind·의식/신전·거주/Factory/Player·다리/방어의 기존 C++ fixture 검사에도 실제 핸들을 공급했다. 이 과정에서 Carrier의 추가 누락이 26행에서 재현돼 같은 범위로 고쳤다(`extracted/e2269-focused26-initial.log`, 최초 433/459). fixture의 기존 물리·난수·효과·오류 기대값은 바꾸지 않았다. 선택된 후단 안의 실제 보유와 정상/오류 복귀 뒤 발급·반납 균형을 함께 검사한다.

Native Session의 21개 가상 표를 C++과 같은 장기 저장소 본문에 직접 분배한다. 대상은 Vortex4, WindFlyer, Arc, Acid, Player, Priest, Ritual4, Dude, Residence, Factory2, Impact, Disc, 장식2다. E2268의 Residence 분배도 이 집합에 포함된다. 공개 `nativeSessionRegular`은 현재 Native 장치와 지정 가상 표를 검사한 뒤 기존 장기 분배기를 호출한다. 별도 힐·그라비테이션·다리·Sprite와 미지 가상 표는 이 집합에 넣지 않았다. 독립 typed 경로와 원래 사건·횟수·payload·반환, 기존 실패 로그/예외 전파를 보존한다.

## 실제 입력 대조

E2267에서 보존한 세 실제 Client의 시각·CRT/SP/State 할당·소켓·문자/확인 입력을 원래 순서로 재생했다. 중단 당시 Remote 프레임6의 callback 활성 잔류가 사라졌고 시작·안정화 여섯 관측까지 정상 진행했다. Host1679/2156, Peer923/1428, Remote160/693의 전체 Session은 차이·무시 항목0이다. 직접 대응103필드·다섯 배열·송신 헤더/버퍼·SP 물리·별도 소유자8값도 모두 일치했다.

Node26의 실제 입력 재생은 1/1, 50,633.4196ms(검사 본문), Node22.23.5는 1/1, 60,286.2969ms였다. 기록 IO와 같은 부모의 제품 실행을 사용했으며 기대 상태·성공 flag·가상 시각을 덮어써서 맞추지 않았다. 게임 창을 새로 띄우거나 실제 공격·사제 포획/희생·승리는 수행하지 않았다.

## 검증과 남은 범위

집중/연관 검사는 Node26·Node22.23.5에서 각각 **775/775**, 실패·취소·skip·todo0이다. Native21 분배/인수 보존, 실제 사제602의 네 복귀 경로, C++ 장기 본문 fixture, 독립 typed Session, 공통 Runtime pin 계약을 포함한다. 로그는 `extracted/e2269-focused26.log`, `extracted/e2269-focused22.log`, `extracted/e2269-replay26-initial.log`, `extracted/e2269-replay22.log`다. 로컬 로그는 Git 제외다.

양쪽 lint·제품 빌드가 통과했다. 웹 번들은6,142,479바이트(한도9.9MB), Electron 작업 트리 번들은7,896,785바이트다. 웹 대응표1,160행·오류0·partial/todo0, Electron228행 원천 일치와 공유 경계56파일·직접 throw28곳/15파일을 확인했다. 웹 번들 최신성·배포 분리·대응표 집중 관문도10/10 통과했다. 대응표의 기존 status/base는 유지하고 이번 판정 근거를 추가했다.

E2266~E2269 네 단위 뒤 정기 웹 Node26 전체 회귀는 **7,359/7,359**, 190,254.8936ms이며 실패·취소·skip·todo0이다(`extracted/e2269-web26-full.log`). 완료 뒤 주기는 Electron1/3·웹 Node26 0/4·Node22 2/8이다. 다음 전체 회귀는 비회귀 완료2단위 뒤 Electron,4단위 뒤 Node26,6단위 뒤 Node22 순이다. Electron 전체와 Node22 전체는 이번 차수 대상이 아니다.

이번 완료는 `d2a3c2c2b1`이다. 아직 도달하지 않은 별도 Session 사건의 전체 동작, 원격 수입 패킷의 최초 스택 할당, 실제 건설 기록 재생 경로는 `d2a3c2c2c`에 남는다. C++에서 관측한 기록 TYPE49는 JS 미구현으로 계속 구분하며 일치 항목에 세지 않는다. 다른 시작 상태·자연 저장 Deck·다른 Factory 조합과 LAN 상위 체크도 열어 둔다.
