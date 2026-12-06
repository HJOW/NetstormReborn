# E1799 실제 ProcessForm 직렬화 분배

2026-12-06. EL-9e1c3b3b2b1b2 완료. 공개 SerializeProcessForm의 실제 파생 분배를 구현했다. private 기본 writer/Host 기본 장치·제품 최초 결합/두 Ready는 미완료다.

## 변경

RawSurfaceStorage의 공개 `serializeProcessForm`은 CPP와 같은 순서로 Dais·Construction·Gun·Wind/Rain/Sun Aviary·Flyer·Timer·Path와 다섯 애니메이션 클래스를 선택한다. 기존 writer 본문을 그대로 사용하며 현재 같은 GameAux 헤더와 caller의 같은 예약을 전달한다. force는 DWORD 전체 비영 판정이다. 타이머는 현재 선언DWORD를 최소4 비교 전 WORD로 자르지 않고 원래 writer에 전달한다.

Path는 실제 Pool 정체성을 먼저 검사한 뒤 임시 RawPathData 인스턴스의 기존 Native writer를 호출한다. 고정 머리 뒤 현재 parent/TYPE과 각 trace 시점의 현재 로그 수준을 읽는다. 초안에서 정적 메서드로 잘못 호출한 부분은 독립 CPP 대조의 첫 실패로 확인해 인스턴스 호출로 수정했다.

애니메이션은 실제 다섯 클래스의 현재 접두만 빌린다. OnAttached로 현재 Form/Parent 메타데이터를 동기화한 뒤 현재 VT가 고르는 발사/회전 헤더를 사용한다. Host 부착·Frame·송신은 시작하지 않는다. 미지 파생을 duck typing/빈 성공으로 받지 않는다.

CPP `WriteDefaultForm`은 public이 아닌 private이다(`RawSurfaceWorld.h`). 공개 보조 API를 임의로 추가하지 않았다. 이 private helper에 도달하는 실제 `RawProcessHostStorage` 기본 전송/공장/Lifecycle 장치와 Storage 최초 결선은 다음 단위에서 구현하고 공개 Host 경로로 검증한다.

## CPP 관측

실제 CPP 공개 SerializeProcessForm과 실제 파생 생성자/초기화/필드를 제품 라이브러리에서 호출했다. 참조 입력과 실제 논리 객체는 모든 파생보다 오래 유지한다. 필요한 생성자 장치는 선택하면 예외가 나는 외부 함수로 공급하며 Frame/생산 효과를 성공 stub으로 대체하지 않는다. 창·게임 프레임·Kernel 부착·소켓·음향을 실행하지 않는다.

- 도구: `elecpj/tools/native-process-write-probe.cpp`, `native-process-write-oracle.mjs`, `native-process-write-oracle/CMakeLists.txt`.
- 자료: `elecpj/tests/fixtures/native-process-write-cpp-20261206.tsv.gz` 및 JSON.
- 18입력×현재 헤더2×parentChanged2×force4×예약4 =1,152행이다. 실제14클래스, Gun/Archer 회전·발사 구분, 미지 파생/다른 Pool을 포함한다.
- force는0/1/0x10000/0x80000000, 예약은0/4/16/2048BYTE다. 현재 타이머/Path 선언DWORD0x12340002는 최소4 비교 전 WORD 축소 오류도 구분한다.
- 원문1,368,308바이트, gzip22,825바이트. 원문 SHA `3e76a8b33f398c4fa6740a60a5efffe94b2df2130d1d77ebd7760ee23eecc140`, 압축 SHA `4241907419118ee4cc2bc23cc801dc67084521174501ad55b3633cf1b6dfdaf3`.
- 전체 caller 버퍼·반환/첫 실패·현재 필드·실제 trace를 보존했다. 애니메이션의 Form/Parent raw 입력은 A5로 바꿔 실제 동기화를 관측한다. Path 전체 runtime은 동일 modulo32 rolling으로 검사하며 padding/포인터를 기대값으로 읽지 않는다. Construction/Timer는 실제 공개 scalar/목록을 기록한다.
- JSON에 실제 CPP writer/생성자·장기 owner·제품 라이브러리/EXE/DLL·실제 컴파일 코드/독립 JS 입력의 SHA를 기록했다. 작업 파일 SHA 전부 일치하며 관측 코드/독립 입력은 LF BYTE로 고정한다.

## 검증

- 초안2번째 검사에서1,152행의 전체 결과가 일치했다. 정적 Path 호출 오류가 있었던 첫 초안은 성공으로 합산하지 않았다.
- Electron 관련22/22, 34.3566031초. 새 고정1152행/압축·원문 출처, 장기 owner/송신·실제 제품 World/Runtime/이전 Fort·TCP27h 접두를 포함한다.
- 웹 관련51/51, 2.1117937초. 기존 typed 송신·Path/Gun/건설/타이머 writer를 검사했다.
- Node22 v22.23.5 집중2/2, 1.5942732초.
- 양쪽 lint/빌드 통과. 웹5,937,229바이트, Electron6,869,429바이트.
- 대응표/공유 경계13/13, 21.0205843초.
- 번들 신선도1/1, 57.1395212초.

## 다음과 유지 범위

Electron215행(port106·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)과 공유 경계57파일/직접 throw29곳·15파일을 유지한다. 해당 storage partial 행과 웹 대응 행에 공개 분배 근거를 덧붙였다.

b1b3은 Native `RawProcessHostStorage`의 기본 전송/공장/Lifecycle 장기 장치와 Storage의 private 기본 writer 최초 결선이다. 그 뒤 b1c Client 장기3장치, b2 Native Session의 경로/주문 분기, b3 첫 Factory/Host 앞 실제 제품 초기화·NativeGameplay guard를 진행한다. 전체 원래 TCP 초안으로 실제7Ah/두 Ready·이전 World·반납 기준을 그대로 확인한다. 현재는 제품 Native 장치 결합을 활성화하지 않았다.

최신 정기 전체는 E1798 Electron1,582/1,582(390.8543417초), E1796 웹 Node26 7,181/7,181(693.1818083초), E1792 웹 Node22 7,178/7,178(633.9250146초)다. 다음은 웹 Node26/22 E1800, Electron E1801이다.

원본/CD·다른 채팅 변경을 보존했고 push하지 않았다. 실제 GUI는 실행하지 않았다. 공격/포획·희생·승리 검사 제한을 유지한다.
