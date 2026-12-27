# E3043 · DN 2.493 — 두 컴퓨터의 메타 전투 시작과 복귀 (2026-12-28)

작업 PC HJOW-Athlon. Windows와 WSL2 `Ubuntu-26.04`를 서로 다른 두 컴퓨터로 썼다. 두 쪽은 IP가 달라(172.30.240.1과 172.30.245.144) 두 앱이 모두 기본 게임 포트 6799를 쓸 수 있고, 한 PC에서는 만들 수 없던 메타 전투의 시작 조건이 생긴다. 모든 실행은 격리한 사용자 폴더를 썼다.

## 고친 결함

| 결함 | 결과 | 수정 |
| --- | --- | --- |
| 방장이 참가자를 받을 때 보내는 중인 바이트가 있으면 연결을 오류로 끝냈다 | elecpj 방장이 참가자를 받지 못함 | `local-tcp-transport.js`: 보내는 중인 바이트는 남기고 아직 묶지 않은 것만 비운다 |
| 메타 지도에서 방장과의 연결이 끊기면 전투 저장을 시도했다 | elecpj에서 매 프레임 오류 | `raw-campaign-session.js`: cpppj처럼 기록만 남기고 저장을 미룬다 |
| 서버가 자기 PC의 방장 주소를 `127.0.0.1`로 알렸다 | 다른 PC의 참가자가 자기 자신에게 접속 | elecpj 서버는 받는 쪽이 실제로 닿은 서버 주소로 알린다. elecpj와 dotnetpj 참가자는 고치지 않은 서버(cpppj `R.exe`)에 들어가도 서버 주소로 바꿔 접속한다 |
| 전투를 떠난 뒤 메타로 돌아오면 닫은 전투의 기록 장치를 계속 불렀다 | elecpj가 메타에 다시 들어가지 못함 | `client-campaign-transport.js`: 닫은 World는 건너뛴다(cpppj의 약한 참조와 같음) |
| dotnetpj 메타 화면 맨 위의 서버 이름 줄이 비어 있었다 | cpppj·elecpj에는 `Main Server` | `ClientNsInfoGlobals.ResolveServerName`: 서버 목록이 없으면 원본 첫 행의 이름만 쓴다. 서비스가 끝난 외부 서버 주소는 넣지 않는다 |

## 실제 창 확인

| 방장(Linux) | 참가자(Windows) | 결과 |
| --- | --- | --- |
| elecpj | elecpj | 시작 → 12초 유지 → 두 앱 차례로 퇴각 → 결과 창의 계속 → 같은 서버의 메타에 다시 입장. 오류 0 |
| elecpj, 서버만 고치기 전 것 | elecpj | 위와 같음. 참가자는 `172.30.245.144:6799`에 접속 |
| dotnetpj | elecpj | 시작 → 20초 유지 → 퇴각. 오류 0 |
| elecpj | dotnetpj | 시작 → 유지 → 퇴각 → 메타에 다시 입장. 고치기 전 서버에서도 서버 주소로 접속 |
| elecpj | cpppj | 시작 → 유지 |

- 시작 안내의 순서(`Connected to server. Transferring.` → `Starting Game` → `Game started!`)와 퇴각 뒤 메타로 돌아오는 화면은 dotnetpj와 cpppj가 같다.
- 메타 전투는 중앙섬이 있는 배치다. `Creating Islands.` 안내는 섬 생성과 같은 프레임에 다음 안내로 바뀌어 2프레임 간격으로 찍은 cpppj와 dotnetpj 화면 어디에도 나타나지 않는다. 중앙섬이 없는 배치는 안내 없이 기록만 남긴다.
- 이 PC에서는 Windows의 `127.0.0.1`이 WSL로 자동 중계되므로 접속 성공만으로 주소 결함을 판정할 수 없다. 연결 목록의 상대 주소로 판정했다.

## 남은 것

- **cpppj:** `R.exe`가 자기 PC의 방장 주소를 `127.0.0.1`로 알리고 cpppj 참가자는 그대로 접속한다. 연결 목록에서 cpppj 참가자의 상대가 `127.0.0.1:6799`임을 확인했다. 실제 두 PC에서는 cpppj끼리의 메타 전투가 시작되지 않는다. 이 단위는 cpppj를 고치지 않았다([CP-METAADDR-1](../LEFT_JOBS.md#cp-metaaddr-1)).
- **elecpj:** 전투 결과 창 뒤에 cpppj·dotnetpj와 달리 제목 그림이 아닌 자기 섬이 보인다([EL-9-91](../LEFT_JOBS.webpj.md#el-9-91)). E3044에서 고쳤다.

## 시험

- 새 시험: 주소 바꾸기(서버·elecpj·dotnetpj), 보내는 중의 모아 보내기 전환, 닫은 World 건너뛰기, 메타의 저장 미루기, 서버 이름. 고친 줄을 되돌리면 실패하는 것을 전환·World·저장 시험에서 확인했다.
- elecpj 서버·메타·LAN 관련 723건, webpj 관련 187건, dotnetpj 관련 320건과 11건 통과. 정기 전체 회귀는 하지 않았다.

## 도구

`elecpj/tools/smoke-meta-start.mjs`에 두 컴퓨터 실행을 더했다(머리 주석에 환경 변수 설명). 방장 앱을 `--remote-debugging-port`로 띄우고 `NETSTORM_META_HOST_CDP`·`NETSTORM_META_HOST_ADDRESS`를 준다. `NETSTORM_META_RETURN=1`은 메타 복귀까지, `NETSTORM_META_EXTERNAL_HOST`·`NETSTORM_META_EXTERNAL_PEER`는 상대가 dotnetpj나 cpppj일 때 쓴다.
