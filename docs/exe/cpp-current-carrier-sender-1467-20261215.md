# CP1467 / WB E2301 — 운반체 현재 송신 경계

**CP1467 완료.** 제품 빌드·관련10건·결선6건과 실제 LAN의 이동 요청 송수신을 확인했다. 이후 별도의 contained 생성 SID 오류가 발생했으므로 원격 수입 수집은 미완료다. 현재/마지막 디컴파일 PC는 HJOW-Athlon이고 디컴파일 원문은 변경하지 않았다.

## 원인과 수정

일반 `BeginLocalConnection`은 `ConnectMotion`을 먼저 실행하고 그 뒤 `Login::Begin`이 현재 `services.carrierRequest`를 설치한다. 기존 pickup/salvage/move는 설치 전 함수를 값으로 복사해 빈 송신 또는 이전 송신을 계속 사용했다. 실제 재현은 [E2299](../elecpj-income-move-precondition-2299-20261215.md)에 있다.

`RawCampaignSession.cpp::ConnectMotion`의 세 경계가 같은 현재 서비스 함수를 **호출 시점에 조회**하도록 바꿨다. 현재 함수가 없으면 해당 송신 지점에서 예외를 내며 빈 성공/직접 수신/가짜 ACK를 넣지 않는다. 모듈/로그인 설치 순서, 대상·패킷·비용·게임 규칙은 바꾸지 않았다.

## 독립 원인 검사

`elecpj/tools/carrier-request-probe.cpp`는 실제 `ConnectBuilding`/`ConnectMotion`이 설치한 세 callback을 호출한다. 접근 지정자만 공개한 검사 헤더를 사용하며 제품 헤더/본문을 테스트용으로 바꾸지 않는다. **송신 결선만의 검사**이며 임의 바이트 span을 외부 sink에 전달한다. 게임 실행·실제 프로토콜·이동 결과 검증으로 합산하지 않는다.

이동·내용물 요청·회수 × 최초 송신 유무의 여섯 실제 Session에서:

- 수정 전 **0/6**. 최초 함수가 없으면 나중 설치도 전달하지 못했고, 최초 함수가 있으면 교체/해제 뒤에도 처음 함수에4회 전달했다.
- 수정 후 **6/6**. 지연 설치·교체를 따라가고, 해제 뒤 실제 예외를 내며 대상·span 보존과 Player·난수·free 개수 불변을 확인했다.
- 원문 결과: `extracted/e2301-carrier-before.jsonl`, `extracted/e2301-carrier-after.jsonl`.
- 빌드: `extracted/e2301-carrier-request-probe/`.

## 제품·연관 검사

- `NetstormCpp`·`NetstormRoot`·`netstorm_world_generation_tests`·`netstorm_carrier_replenish_tests` Release 빌드 성공(`extracted/e2301-cpp-final-build.log`).
- 실제 이동/로컬 전송 검사1건·반복 자원 줍기/로컬 전송 검사1건·운반체 삭제/자원 보충8건, 합계 **10/10** 통과(`extracted/e2301-final-*-focus.log`, `extracted/e2301-final-carrier-related.log`).
- 제품 EXE SHA-256: `e479916d3a3c6ad0224dca16d3112be80c22084d30be32d5cb359e3b36cf5434`.
- **광범위 Session 검사는 통과 아님.** 수정 전/후 모두 `--filter CampaignSession_` 실행에서 같은 순서의 CHECK 실패20개(2812·2844·5060)와 종료 `0xc0000005`를 확인했다. 원문은 `extracted/e2301-campaign-baseline.log`와 `extracted/e2301-campaign-related.log`다. 기존 실패의 근본 수정이나 전체 C++ 회귀 완료를 주장하지 않는다. 기선 비교 뒤 수정 코드를 복구하고 제품/집중 검사를 다시 빌드·실행했다.

## 실제 세 Client

`extracted/e2301-income-current-sender/`에 새 실행을 보존했다. 관측 EXE는 기존 E2285를 덮어쓰지 않은 `extracted/e2301-lan-scene-oracle/Release/Netstorm.exe`, SHA-256 `dafb30aaaa6e66a5b54eeef42cfea47e08522f9fc0b82fb67c55786112e8ca92`다. HJOW-Athlon 실행 예외와 Client별 `NETSTORM_USER_DATA` 격리를 적용했다. 공격·포획·희생 명령은 사용하지 않았다.

- 미리보기 취소·골렘 SID15380 실제 선택 뒤 이동 입력이 예외 없이 복귀했다(`peer/income-selected-1.tsv`·`peer/income-order-1.tsv`).
- 실제 peer 프레임2175 송신·host 프레임2995 수신의 요청은 모두 `01401200143c00000f4300005c4200000000`(18바이트)다. 읽기 전용 판독 요약은 `extracted/e2301-move-wire.json`이다.
- 이후 peer/remote가 `contained 생성 SID 범위 오류`로 종료해 세 종료코드는 **0/1/1**이다. `result.json`의 MCP 오류 `OSError(22)`만 원인으로 삼지 않고 두 Client의 FATAL을 구분했다. 첫 콘솔 해독에서 ‘부모’로 잘못 적은 것을 UTF-8 원문(`peer` 로그124행)으로 정정했다.
- 이 실패는 **CP1468 선행 조사**로 남긴다. 자원 반납/원격 수입 호출을 확인하지 않았으며 성공 fixture를 생성하지 않았다.

## webpj·elecpj·DN 영향

일반 Electron 제품은 이미 현재 World의 실제 Login으로 지연 전달하는 closure를 준비해 기존 미연결을 피한다(`netstorm-general-battle-start.js:51~52`, Node26·22 기존 제품 검사 각1/1 통과). 다만 공유 세 모듈은 초기 함수를 여전히 보관해 교체/해제의 의미가 다르다. WB E2301에서 같은 현재 서비스 조회로 맞추고 웹②·EL②로 판정한다. DN은 아직 해당 장기 이동 조립 이식 전이므로 향후 CP1467을 기준으로 한다(코드 변경 없음).
