# E1797 장기 Squid 송신 storage API

2026-12-06. EL-9e1c3b3b2b1a 완료. 실제 제품 최초 장치 설치/두 Ready는 미완료다.

## 변경

`RawSurfaceStorage`에 CPP의 `BindTransmissionDevices`·`UsesNativeTransmissionDevices`·`BroadcastProcessForm`을 옮겼다. 첫 Factory/Host/World/송신기 앞에서 실제 방송/연결/대상 callable 세 칸을 값으로 보관한다. 등록 자체는 장치를 선택하거나 World/난수를 만들지 않는다. 같은 최초 구간의 재결합은 CPP처럼 허용한다. 호출자가 원래 장치 그릇을 바꿔도 보관한 callable은 유지된다.

장기 `Transmission`은 실제 장치를 결합한 경우 같은2048BYTE 예약을 Native mutable 방송/대상 함수에 전달한다. 연결 관문도 현재 장기 장치를 읽는다. 결합하지 않은 웹/독립 typed는 기존 World의 const 송신/Runtime pin을 유지한다. Native 선택은 실제 callable 유무이며 임의 성공/상태 flag를 추가하지 않았다.

`BroadcastProcessForm`은 signed32 길이의 범위→장치→양수 순서다. 길이0도 먼저 실제 Native 장치를 요구한다. 양수 길이는 그 크기로 버퍼를 잘라 보내지 않고 같은 전체2048BYTE를 전달한다. 실제 observer가 선언 길이를 확정하는 기존 계약을 유지한다.

제품 초기화는 아직 이 API를 호출하지 않는다. 기존 typed 동작은 유지되며, Native Session 분기/ProcessForm writer/Client 장치를 연결한 뒤 처음부터 활성화한다. NativeGameplay의 선행 guard도 그 단계에서 연결한다.

## CPP 관측

창·프레임·소켓·음향 없이 제품 라이브러리의 실제 공개 저장소/Pool/Factory/Transmission/압축 관찰기를 호출했다. 독립188TYPE·빈 실제 프레임 표를 구성하며 원본 게임 자료를 수정하지 않는다.

- `elecpj/tools/native-squid-transmission-probe.cpp`
- `elecpj/tools/native-squid-transmission-oracle.mjs`, `native-squid-transmission-oracle/CMakeLists.txt`
- 고정 자료 `elecpj/tests/fixtures/native-squid-transmission-cpp-20261206.tsv`와 JSON.
- 전체27행: 최초 장치 등록/누락·먼저 만든 writer/Host/Factory·값 복사/재결합·대여10, 일반/압축 방송·대상/미연결/첫 송신 예외7, Native 유무×방송 길이(-1/0/1/2048/2049)10.
- 46,290바이트, SHA-256 `f29060e94a05e58dc8c1695b2c24e1013791cf40eb79302d3428bcef70ad66ab`.
- 일반/압축 송신은 실제 같은 버퍼의 주소 여부·전체2048BYTE·전달 후 버퍼 전체·첫 오류와 호출 순서를 비교한다. 압축 관찰기는 실제 송신 callback 안에서 원래 함수로 실행하며 시험 코드가 선언 길이를 보정하지 않는다.
- JSON에는 실제 제품 소스/라이브러리·EXE/DLL·probe/collector/CMake/독립 JS 입력의 SHA를 보존했다. 작업 파일 SHA 전부 일치. 관측/독립 입력 LF BYTE는 `.gitattributes`로 고정한다.

## 검증

- Electron 관련26/26, 58.7607313초. 새 CPP27행과 Native26F·현재 제품 World/Runtime pin·Fort 복귀·실제 TCP27h 접두 검사를 포함한다.
- 웹 관련49/49, 4.8887271초.
- Node22 v22.23.5 집중3/3, 1.121684초.
- 기존 웹 관련 첫 실행48/49는 과거 Native 방송 메서드 부재의 TypeError 기대1곳이 원인이었다. 구현된 API는 실제 Native 장치 부재를 원문 오류로 거부하므로 해당 위치/메시지를 확인하도록 갱신했다. 재검사는 위49/49다.
- 최종 양쪽 lint/빌드 통과. 웹5,934,746바이트, Electron6,866,946바이트.
- 대응표/공유 경계13/13, 62.8434541초.
- 번들 신선도1/1, 107.6476744초. 재빌드 BYTE가 추적 번들과 일치한다.
- probe/collector/CMake/독립 JS 입력의 Git index SHA도 JSON과 일치했다.

## 대응표와 다음 작업

웹의 typed 부모와 분리해 `RawSurfaceStorage.cpp`를 Electron web-split 원천에 추가했다. 총215행: port106·adapt25·partial11·todo60·skip12·-1. root57의 port45·adapt12는 유지한다. 새 행은 Native 하위가 남아 partial이다. 공유 경계57파일·직접 throw29곳/15파일도 유지한다.

b1을 세 단위로 나눴다. 이번 a는 최초 장치/같은 예약/방송 API다. 다음 b는 `SerializeProcessForm`/기본 Form writer의 현재 헤더·실제 파생 분배와 NoWorld 관측이다. c는 실제 Client 장기3장치의 Player→NULL 노드→로컬 제외/Source 수명·현재 Registry mutable 송신이다. 그 뒤 b2의 Native Session(경로 헤더·주문 spawns/정기/방송 등), b3의 제품 최초 초기화/NativeGameplay guard·원래 두 Client TCP 재시도를 진행한다.

정기 전체는 직전 E1796 웹 Node26 7,181/7,181(693.1818083초), E1795 Electron1,572/1,572(527.1826118초), E1792 웹 Node22 7,178/7,178(633.9250146초)다. 다음은 Electron E1798, 웹 Node26/22 E1800이다. 이번 집중 검사를 전체 회귀로 합산하지 않는다.

원본/CD·다른 채팅 변경을 보존했고 push하지 않았다. 실제 GUI는 실행하지 않았다. 공격/포획·희생·승리 검사 제한을 유지한다.

재관측은 저장소 최상위에서 `cmake -S elecpj/tools/native-squid-transmission-oracle -B elecpj/out/native-squid-transmission-oracle -A x64`, `cmake --build elecpj/out/native-squid-transmission-oracle --config Release` 뒤 `node elecpj/tools/native-squid-transmission-oracle.mjs elecpj/out/native-squid-transmission-oracle/Release/native-squid-transmission-oracle.exe elecpj/out/e1797-repro.tsv`로 실행한다. 새 출력 경로를 지정하며 기존 고정 자료는 덮어쓰지 않는다.
