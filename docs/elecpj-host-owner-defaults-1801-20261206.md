# E1801 Host Lifecycle/Factory 기본 owner

2026-12-06. EL-9e1c3b3b2b1b3b 완료. 기본 장치 등록과 Host의 실제 소비를 구현했다. Native 제품 초기화·Storage private writer 최초 결선과 두 Ready는 미완료다.

## 구현

RawProcessHostStorage는 최초 Host 앞에서 Lifecycle의 삭제 getter/Regular/자산 getter와 Factory의 공장 getter/공통 깊이 getter를 값으로 보관한다. 누락·중복·Host 선행을 거부하고 실패 뒤 정상 재시도를 허용한다. 등록 시 외부 함수를 실행하거나 Host/Kernel을 만들지 않는다. 첫 Host는 기존 전송→공장→Lifecycle 순으로 결합한 뒤 게시한다.

SquidProcessHost는 소비 위치에서 현재 World의 실제 장치를 우선한다. NoWorld에서는 보관한 기본 장치만 선택하고, 대여 반납 뒤에는 같은 기본 장치로 돌아온다. 현재 대여에 필요한 공장/깊이/선택/가상 삭제가 없으면 그 위치에서 오류를 전달한다. 현재/기본 삭제기·공장은 같은 실제 Pool을 검사한다. Regular의 빈 현재 처리기는 CPP처럼 기존 payload 예약을 따른다.

공장 선택을 생성/Take·공통 부착·Unpop에 적용했다. SharedRegular는 실제 현재 깊이 DWORD를 읽고 0이 아니면 원문70 진단 후 현재 TYPE을 다시 읽는다. Native 기본 Lifecycle이 결합된 Host는 전체 DWORD selectedRaw를 제공하며 Kill은98/99 진단의 정상 복귀 후 현재 가상 삭제 분배기를 호출한다. 같은 Native 장치가 없는 typed Host는 기존 삭제 계약을 유지한다. 호출의 실제 Runtime 보유/예외 반납은 기존 외곽을 사용한다.

## CPP 관측

공개 CPP RawProcessHostStorage/Host API와 실제 Pool·Kernel·삭제기·공장을 사용했다. 창·게임 Frame·소켓은 실행하지 않았다. 외부 효과는 선택 기록 후 예외를 전달하거나 실제 입력 DWORD/원문 진단을 관측한다. 실제 Regular는 공개 API로 생성/실행한다. 성공 World/Ready를 합성하지 않는다.

- `elecpj/tools/host-owner-defaults-probe.cpp`, `host-owner-defaults-oracle.mjs`, `host-owner-defaults-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/host-owner-defaults-cpp-20261206.tsv`와 JSON, 독립 JS 입력 `host-owner-defaults.test.mjs`.
- 95행/13,256바이트, SHA-256 `8bdcec90eecc9d558ea2a0abc6ab2913a4ad9729a7288f17151fca277eb54068`.
- 등록18행: 두 집합의 최초/누락·중복·Host 선행·값 보관·실패 재시도·실제 Kernel/17.5초 지연 결합과 같은 Host 정체성·조기 호출0.
- 소비77행: 11동작×NoWorld/현재/실제 반납/현재 누락/다른 기본 Pool/기본 미설치/결합 후 현재 Pool 변경. 공장·깊이·삭제·선택·Regular·Kill invalid/dead/valid/진단 실패·자산 emit의 원문 오류·효과 순서·전체 DWORD·진단 후 TYPE52·예외 후 activeCalls0을 대조한다.
- 현재 Runtime을 외부에서 계속 보유해도 실제 Use 반납 뒤에는 기본 장치가 선택된다. 장기 기본 getter 실패를 가짜 World로 우회하지 않는다.
- 최초 JS 검사에서 잘못 쓴 Pool 메서드 이름을 실제 `allocated`로 교정했다. 최종95행의 실제 probe/collector/CMake/독립 입력 SHA를 고정했으며, 이전54행 초안은 Git 제외 out에 보존했다. 기존 fixture는 바꾸지 않았다.

## 검증

- 집중 CPP95행2/2, 0.3687178초. Node22 v22.23.5 집중2/2, 1.5916383초.
- Electron 관련23/23, 38.5138291초. 현재 제품 World/Runtime/Fort 복귀·TCP27h 접두·기본 전송과 파생 writer를 포함한다.
- 웹 관련83/83, 10.1801685초. 최초82/83 실패는 기존 NoWorld 검사의 넓은 오류 문구 기대값이었다. CPP95행 regular/none의 정확한 오류로 갱신한 뒤 통과했다. 실제 상태나 fixture를 보정하지 않았다.
- 양쪽 최종 lint·두 빌드 통과. 웹 번들5,939,927바이트·Electron 번들6,872,127바이트.
- 대응표/경계 집중13/13, 27.3530161초. 공유 경계57파일·직접 throw29곳/15파일을 유지한다.
- 번들 신선도1/1, 67.09036초. 정기 Electron 전체1,587/1,587, 396.5002631초로 통과했다(실패·취소·미실행·todo0). 다음 정기는 E1804다.

## 남은 일

대응표는216행(port106·adapt25·partial12·todo60·skip12·-1), root57(port45·adapt12)이다. RawProcessHostStorage 행은 partial을 유지한다. CPP Clear/Reclaim의 ClearCall은 실제 runtime.pin도 보유하므로 다음 E1802에서 공개 API의 정상/첫 예외와 반납 재진입을 대조한다. 이어 Storage.Processes의 private 기본 writer·공장/Lifecycle 최초 결선, Client 장기3장치·Native Session 미연결 분기·제품 최초 설치와 guard·실제 두 Client 전체 TCP 재시도가 남는다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
