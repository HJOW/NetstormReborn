# E1828 장기 기본 Regular — 주문(Bomb) 16VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3c2`를 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 원문 41e6a0을 공유하는 주문 16개 현재 VT(`503188`·`5026a0`·`502778`·`502840`·`502908`·`502b70`·`5029d0`·`502aa8`·`5030c0`·`502448`·`502370`·`502510`·`5025d8`·`502e68`·`502f30`·`502ff8`)를 공유 Storage에 연결했다. 전체 87VT 중 E1824~E1827에 이어 68VT가 끝났고 파생19VT·제품 활성화는 남는다. 직전 단위는 [E1827 운반](elecpj-carrier-regular-1827-20261208.md)이다.

## 구현과 범위

- `#getBombRegular()`가 기존 `RawBombRegular`를 장기 Storage에 한 번 구성한다. 현재 권한은 같은 장기 권한, 로컬 소유자는 실제 PostPop 장치(`localOwner`), TYPE별 첫 프레임(A 글자 구간 시작)과 시전 시간은 호출 시점의 현재 값을 읽는 188칸 살아 있는 표이며 시전 시간은 E1827의 `#getBombCastTimes`와 같은 표를 공유한다.
- 패킷 헤더 상태는 보호 PE의 `5f01`과 `00544c6c`의 최초 BSS WORD 0(작성 때 최소 4로 올림)을 유지한다(C++ `bombState_{.effect={0x5f,1,0}}`). 첫 구현이 Session 기본값 10을 가져와 길이 칸이 달랐고 관측으로 교정했다.
- 검색 배열 400바이트는 확보 더미(`#bombSearchMemory`)로 추적하며 `bombSearchReservations`로 누락 후단/예외 뒤 해제 여부를 진단한다. 확보 크기·해제 순서 오류는 CPP와 같은 문구다.
- 새 공개 연결 `bindBombRuntime(runtime)`: 시전 플레어 `notice`·전체 대상 검색 `targets`·전체 효과 수신 `receive`만 현재 World 후단이며 실제 전체 owner를 pin한 채 함수 사본으로 호출한다. 미연결·pin 누락·owner 반납·본문 누락의 첫 오류 문구는 CPP와 같다. 기존 약한 대여(`#bindFormRuntime`)를 재사용해 중복 대여를 거부하고 반환 release는 자기 대여만 푼다.
- 방송은 같은 Native mutable 방송 장치로 직접 보내고, 일반 웹·typed World의 Bomb 정기(`raw-campaign-session-devastation.js`)는 바꾸지 않았다. 미이식 파생 19VT는 `World없는현재VT의전용Regular몸체미설치`를 유지한다.

## C++ 공개 관측

`elecpj/tools/bomb-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/bomb-regular-cpp-20261208.tsv` 216행과 옆 JSON이다. bind 칸은 `대여상태,대상 수,수신 뒤 정지`이며 대여 상태는 0 미결합·1 정상·2 pin 없음·3 pin 빈 값·4 본문 없음·5 대상 검색 예외·6 효과 수신 예외다. 행 끝 칸은 실행 사건과 인접 사건의 Regular, 슬롯, 공통 깊이, 남은 SID, 확보한 검색 배열 수, Kernel 개수, 같은 게임 난수의 다음 값이다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 열여섯 VT 공통 | 128 | 초기화(운반체 없음/있음/비서버)·진행 프레임·시전 임계 경계·발사(대상 3개, 방송/수신/해제)·비서버 발사 차단·수신 뒤 부모 정지(−1) |
| 시전 비교(대표 VT) | 64 | count 0/1/임계/임계+1/2배/최대/음수 × payload 1/0.5/2/−1/−0/0/NaN/∞ |
| 대상 | 5 | 0/1/2/100개와 101개(초과 오류) |
| 대여·메모리 | 9 | 미결합·pin 없음·pin 빈 값·본문 없음·검색 예외·수신 예외(해제 보장), 초기화 경로의 미결합/본문 없음/pin 없음 |
| 그 밖 | 10 | 운반체 WORD 패킷, 프레임 경계/감김/NaN, 무시되는 사건 번호, 범위 밖 TYPE, 정지 상태 부모, 수신 뒤 정지 |

예외 유무·문구·효과 순서·패킷 210바이트 전체·raw 슬롯·살아 있는 Regular 비트·남은 SID·확보 배열 수·Kernel 개수·난수 다음 값이 CPP와 모두 같다. 허용한 차이는 이 단위 밖 공유 모듈의 공백 표기뿐이다: `squid-postpop.js`의 미복원 오류, `raw-bomb-regular.js`의 두 진단(`Bomb Regular 대상 100개 초과`·`현재 TYPE 범위`)이 CPP와 공백만 다르다.

```powershell
cmake -S elecpj/tools/bomb-regular-oracle -B extracted/elecpj/bomb-regular-e1828 -A x64
cmake --build extracted/elecpj/bomb-regular-e1828 --config Release
node elecpj/tools/bomb-regular-oracle.mjs extracted/elecpj/bomb-regular-e1828/Release/bomb-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/bomb-regular.test.mjs
```

## 검증

- 새 집중 검사 217/217(관측 216행 + fixture SHA/16VT 확인 1).
- 변형 확인 23건 중 20건을 실패로 검출했다(VT 집합 누락·분배 제거, 권한 항상 참, 로컬 소유자 어긋남, 헤더 길이, notice·검색·수신 인자, 프레임 flags·delta·첫 프레임·시전 시간, 확보/해제 누락, 방송 생략, pin 소유자/함수/본문 검사, 오류 문구). 처음에는 권한 항상 참이 살아남아 비서버 발사 차단 행을 추가해 잡았다. 미검출 3건은 호출로 닿지 않는 내부 방어다: 확보 크기 검사(본문은 항상 400을 요청), 해제 순서 검사(확보 없이 해제하는 경로가 없음), 방송 패킷 사본(관측 방송 장치가 길이를 바꾸지 않음).
- 정기 전체 회귀(이 단위에 도래): Electron 2,666/2,666(559.9초), 웹 Node26(v26.13.0) 7,185/7,185(753.1초), 실패·취소·미실행·todo 0. 회귀 도중 같은 작업자가 문서/README만 고쳤고 번들은 다시 빌드하지 않았다. 게임 창 실행은 없다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다.

## 다음 단위

남은 파생19VT는 Dude·Wind 2(c2c3c3), 의식·신전·Residence·Factory·Player 12(c2c3d), 다리·Arc·Acid·Ice·Fence 5(c2c3e)다. 다음은 E1829 `c2c3c3`(Dude/Wind 2VT)이다.
