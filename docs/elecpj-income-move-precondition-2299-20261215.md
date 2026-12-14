# E2299 — 원격 수입 수집의 취소/선택 교정과 C++ 송신 선행

## 입력 교정

`cpp_remote_income.py`에 실제 미리보기 취소와 유닛 선택 관문을 분리했다.

- C++ `GameWorld.cpp`의 `raw_cursor` 열은 lockDepth·legal·type·**preview** 순서다. legal이나 이전 type이 남았다고 미리보기가 남은 것은 아니다.
- 미리보기가 있을 때만 Escape를 보내고 실제 preview0을 확인한다. 우클릭 회전을 취소로 간주하지 않으며 빈 커서에서 Escape 게임 메뉴를 열지 않는다.
- 이미 골렘이 선택됐으면 재클릭하지 않는다. 다른 유닛은 원래 우클릭 해제로 selected0을 확인한 뒤 골렘을 선택한다. 자원 클릭 전에 실제 selected SID와 골렘 종류를 확인한다.
- 같은 입력 보존 파서는 인수 없는 `esc`를 그대로 보존하며 잘못된 Escape 인수·빈 클릭을 거부한다. 실제 JS 같은 입력 재생 본문의 추가 입력 소비는 c2b에서 처리한다.

이로써 E2291의 커서 잔류 추정을 정정했다. 입력/상태/성공값을 직접 쓰는 보정은 없다.

## 실제 재현

기존 E2285 검사 EXE(SHA-256 `7ee00a58ca636649e9450959da24d90bd380ddc5d1b1d5b8d51a2445d5bd584f`)와 격리한 세 사용자 루트를 사용했다. 결과는 `extracted/e2299-income-cancel-confirm/`이다.

`peer/income-selected-2.tsv`의 실제 관측:

```text
selected 15380
raw_cursor 2 1 82 0 ... 
object 15380 sunWalker 2 ... 122 46 ... 50 ...
```

즉 미리보기는 없고 실제 owner2 골렘 SID15380이 선택된 상태였다. 자원 이동을 이어서 실행한 뒤 `peer/UserData/logs/20261215051028.log:106`에 다음 치명 예외가 기록됐다.

```text
main 최상위: class std::logic_error: 운반체 이동의 실제 하위 미연결
```

host/peer/remote의 실제 종료는 **0/1/0**이다. 성공 fixture로 보존하지 않았으며 실제 원격 수입 발생 수집 c2a와 같은 입력 재생 c2b는 미완료다. 포획·희생·공격·승리는 수행하지 않았다.

## C++ 선행 원인

`RawCampaignSession.cpp::BeginLocalConnection`의 일반 전투는 `ConnectMotion` 등 게임 모듈을 먼저 만든 뒤 `Login::Begin`을 호출한다. 반면 `RawCampaignSessionLogin.inc::Begin`에서 `services.carrierRequest`를 나중에 설정한다.

`ConnectMotion`에는 다음 세 값 복사가 있다.

```text
pickup.send = services.carrierRequest
salvage.send = services.carrierRequest
move.send = services.carrierRequest
```

일반 전투의 빈 송신 함수 복사는 나중 설정을 따라가지 않는다. `RawCarrierMove`의 나머지 경계는 실제 closure로 채워져 있지만 이 send가 비어 있어 이동 송신 지점에서 예외가 난다. 원본 기능을 추가하는 것이 아니라 복원 C++의 현재 전송 결선 누락이다. **CP1467**에서 현재 서비스의 호출 시점 조회로 고치고 관련 단위 검사·실제 수집을 재검증한다. 마지막 디컴파일/현재 PC는 모두 HJOW-Athlon이며 디컴파일 원문은 바꾸지 않았다.

## 검사

- Python 수집기 관문 **4/4**·구문 검사 통과.
- Node26·Node22 입력/수입/Session 관측 관련 각각 **13/13**, 실패·취소·skip·todo0.
- Electron lint·대응표228행 원천 일치·공유 경계56파일/직접 throw28곳 통과.
- 제품·C++·웹 소스·기존 fixture 변경 없음. 다음은 차례가 된 웹 Node22 전체 회귀, 이어 CP1467 선행 수정이다.
