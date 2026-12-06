# E1804 공통 삭제의 현재 선택 DWORD

2026-12-06. EL-9e1c3b3b2b1b3c2a2 완료. 공통 삭제기의 selectedRaw 소비를 연결했다. 장기 선택/기본 부모·Storage 제품 최초 결선과 두 Ready는 남는다.

## 변경

RawSquidDestroy의 typed/PATCH 삭제는 현재 selectedRaw가 있으면 실제 uint32 DWORD를 우선한다. 상위 비트를 SID로 미리 줄이지 않고 현재 SID와 비교한다. selected만 있는 기존 경로는 유지한다.

typed의 최초 장치 검사는 emit과 두 선택 함수 중 하나를 요구한다. 실제 선택 위치에서는 앞선 전송 효과가 교체한 현재 함수를 다시 읽는다. 전송이 함수를 모두 비우면 CPP의 bad_function_call을 같은 부분 효과 뒤 전달한다. PATCH는 원문처럼 전송 뒤 두 함수를 값으로 고른 뒤 선택 장치 누락을 판단한다. 선택/해제의 첫 예외는 이미 기록된 dead/로그/가상 효과를 되돌리지 않는다.

## CPP 근거

- 공개 CPP RawSquidDestroy와 실제 Pool/Unpop을 사용했다. pre/post 효과는 공개 CompletePreDestroy/CompletePostDestroy를 정확히 한 번 실행하며 전체 실제 슬롯과 Pool 반납을 관측한다. GUI·게임 Frame·소켓은 실행하지 않았다.
- `elecpj/tools/destroy-selection-probe.cpp`, `destroy-selection-oracle.mjs`, `destroy-selection-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/destroy-selection-cpp-20261206.tsv`와 JSON, 독립 입력 `destroy-selection.test.mjs`.
- 600행/193,595바이트, SHA-256 `85f3e2485cbd7089a60dce349475176f7da0553ddffc0ccf6a2ea18a61587a3b`.
- typed/PATCH×WORD/raw/둘 다/없음×0/같은 SID/상위 비트가 있는 같은 하위 SID/최상위 영역/FFFFFFFF×flags3×정상/조회 첫 예외/해제 첫 예외/전송 중 raw 설치/전송 중 전체 제거다.
- 정확한 함수·효과·로그/진단 순서와 원문 오류, 전체 슬롯 BYTE·pre/post 깊이·현재 freeCount/삭제 기록 크기를 비교한다. 전송 후 설치는 Native 장치 없음의 조기 성공이나 초기 캐시로 대체하지 않는다.
- 변경 전 첫 실패는 typed word의 전송 후 raw 설치를 무시하던 사례였다. 수정 후 같은600행과 전체 물리 관측이 일치했다. CPP/라이브러리·EXE/DLL·실제 컴파일/독립 입력 SHA를 고정했고 기존 fixture는 바꾸지 않았다.

## 검증

- CPP600행 집중1/1, 0.6693634초. Node22 v22.23.5 집중1/1, 1.4495161초.
- 제품 관련22/22, 37.6088046초. 실제 World/Runtime/Fort 복귀·TCP27h 접두와 Form 분배/장기 Host·Clear/Reclaim을 포함한다.
- 웹 관련89/89, 23.8897712초. 기존 typed·PATCH 삭제/진단 정상 복귀·혼합 Form과 실제 World를 포함한다.
- 양쪽 lint·두 빌드 통과. 웹 번들5,941,543바이트·Electron 번들6,873,743바이트.
- 대응표/경계13/13, 15.0469916초. 공유 경계57파일·직접 throw29곳/15파일 유지.
- 정기 Electron 전체1,592/1,592, 398.2543964초로 통과했다(실패·취소·미실행·todo0). 같은 소스의 웹 Node26 v26.13.0 전체도 순차 실행해7,181/7,181, 398.5308059초로 통과했다(실패·취소·미실행·todo0, 번들 신선도 포함). 다음 정기는 Electron E1807·웹 Node26/22 E1808이다.

- 원문 크기는 수집된 LF 파일로 재확인했다. E1802 문서의 CRLF 콘솔 출력량1,707바이트는 실제 LF 원문1,692바이트로 문서만 정정했다. 기존 fixture와 SHA는 바꾸지 않았다.

## 다음 작업

RawSquidDestroy.cpp를 Electron 분할 원천에 추가했다. 대응표218행(port109·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)이다. Native 공통 삭제 선택은 port다.

다음은 공개 BindProcessDevices/CurrentProcessSelection의 최초 장기 선택 장치와 실제 지연 BaseDestroy다. 이어 DefaultProcessAssetHooks·장기 Form/Regular 부모·private writer와 Storage.Processes 최초 결선, Client 장기3장치·Native Session·제품 최초 설치/guard·두 Client TCP 전체 재시도를 진행한다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
