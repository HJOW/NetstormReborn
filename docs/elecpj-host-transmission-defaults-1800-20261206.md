# E1800 장기 Host 기본 전송 표 인계

2026-12-06. EL-9e1c3b3b2b1b3a 완료. 장기 저장소의 기본 전송 보관/첫 Host 인계를 구현했다. Lifecycle/Factory 기본 장치와 Storage private 기본 writer·제품 활성화/두 Ready는 미완료다.

## 변경

RawProcessHostStorage에 `bindFormTransmissionDefaults`를 추가했다. 최초 Host 앞에서 writeData/writeFullData/packet/transmit과 assertion의 실제 callable을 모두 검사한 뒤 값으로 보관한다. Host 생성 뒤와 중복 결합은 거부하며 실패한 결합은 현재 표를 부분 게시하지 않는다.

첫 Host getter는 같은 실제 Kernel/상태/현재 대여 getter로 Host를 구성하고, 보관한 기본 전송/진단을 기존 `SquidProcessHost.bindDefaultFormTransmission`에 전달한 뒤 Host를 게시한다. 등록 자체는 Host·독립 Kernel을 만들거나 외부 장치를 호출하지 않는다. 이미 이식된 Host의 현재 대여 전송 우선순위와 반납 후 기본 전송 선택을 재사용한다.

## CPP 근거

공개 RawProcessHostStorage/SquidProcessHost API와 실제 Pool/Kernel/FrameTime을 창·Frame·프로세스·파일·소켓 없이 호출했다. 외부 전송 장치는 조기 선택되면 기록 후 예외를 내며 성공 stub을 제공하지 않는다.

- `elecpj/tools/host-transmission-defaults-probe.cpp`, `host-transmission-defaults-oracle.mjs`, `host-transmission-defaults-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/host-transmission-defaults-cpp-20261206.tsv`와 JSON.
- 11행: 정상, 네 전송/진단 누락5, 중복, Host 선행, 외부 그릇 변경, 실패 후 정상 재시도, 기본표 뒤 실제 Kernel/시각 결합.
- SHA-256 `2ee981a30f5f7eda3f24a224ca5919e7b4db9cf2d95f881da337f474c2864e2d`.
- 실제 Host의 수동 기본표 재결합 결과로 기본표 인계를 구분하고, 같은 Host 정체성/실제 Kernel 주소·외부 장치·현재17.5초/조기 호출0을 비교한다. 단순 등록이 독립 Kernel을 만들면 뒤 실제 장치 결합이 실패하므로 그 경계도 관측한다.
- 테스트의 불필요한 초기값2곳은 lint가 찾아 제거했다. 관측 자체는 다시 수집한 원문 BYTE가 동일함을 확인했고 최종 독립 입력 SHA로 출처를 확정했다. 이전 초안 출처는 Git 제외 out에 보존했다.
- JSON의 실제 제품 소스/라이브러리·EXE/DLL·probe/collector/CMake/독립 입력 SHA와 작업 파일은 모두 일치한다. 실제 컴파일/독립 입력·TSV는 LF BYTE로 고정한다.

## 검증

- Electron 관련18/18, 39.8420712초. 새11행과 파생 writer1152행·현재 제품 World/Runtime/Fort 복귀·TCP27h 접두를 포함한다.
- 웹 관련37/37, 1.871886초. 기존 Host 대여/단일 Clear/반납/기본 전송 경로를 검사했다.
- Node22 v22.23.5 집중1/1, 0.4997702초.
- 웹/전자판 최종 lint와 두 빌드가 통과했다. 웹 번들5,937,603바이트·Electron 번들6,869,803바이트다.
- 대응표/경계 집중13/13, 21.3176648초.
- 정기 웹 Node26 v26.13.0 전체7,181/7,181, 402.6410454초(실패·취소·미실행·todo0). 같은 소스의 Node22 v22.23.5 전체도 순차 실행해7,181/7,181, 513.326519초로 통과했다(실패·취소·미실행·todo0).

## 남은 범위

Native 기본 장치가 남은 RawProcessHostStorage.cpp를 Electron web-split 원천에 추가했다. 총216행(port106·adapt25·partial12·todo60·skip12·-1), root57(port45·adapt12)이다. 새 행은 전송 인계만 완료되어 partial이다. 공유 경계57파일·직접 throw29곳/15파일을 유지한다.

다음 b1b3b는 Host의 Lifecycle/Factory 기본 owner와 NoWorld 소비/현재 대여 우선순위다. b1b3c는 Storage.Processes의 최초 기본 장치와 private WriteDefaultForm 결선이며 public Host 경로에서 검증한다. b1c Client 장기3장치, b2 Native Session, b3 제품 최초 설치/guard와 원래 두 Client TCP 전체 재시도는 뒤에 남는다. 현재 제품 Native 장치 결합은 활성화하지 않았다.

원본/CD·다른 채팅 변경 보존·push 금지·공격/포획·희생·승리 검사 제한을 유지한다. 실제 GUI는 실행하지 않았다.
