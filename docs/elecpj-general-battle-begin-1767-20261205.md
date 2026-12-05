# E1767 — 일반 Login State7 후반 몸체

EL-9e1c2b1의 `BeginGeneral` 몸체를 Electron 모듈로 이식했다. 실제 Session/Login의 같은 Zone·State·Clock·옵션과 외부 State 확정을 검사했다. 공통 Begin 연결 앞단·같은 현재 장치 접합과 비동기 OS 완료는 c2b2, Native Fort/전투 섬·완료·제품 Start caller는 c2c/d·c3/e에 남는다. 일반 World 공장의 기존 미연결 오류를 로그인 성공으로 바꾸지 않았다.

## 구현과 원문 순서

근거는 `cpppj/src/client/RawCampaignSessionLogin.inc::Login::BeginGeneral`과 같은 Login의 `InstallZone`·`SetUiMode`다. 이를 포함하는 `RawCampaignSession.cpp`의 마지막 커밋은 `798369eb46de2ba2c23119c185804a6c37822863`이며, Login.inc의 마지막 커밋은 `84182644ad4805ae95e95e9a2b97df73f8decf81`이다. 실제 사용한 CPP 파일/계열 inc·하위 라이브러리 해시는 고정 관측 메타데이터에 있다.

`beginGeneralBattleLogin`은 외부 현재7·같은 미소비 요청/캡처·실제 전송과 비미션 모드를 요구한다. 벡터 요청의 Zone 표식/물리 일치 뒤 simul listener를 선택하고, pending일 때만 실제 Zone을 설치한다. Native 할당은 설치에 사용한 당시 token을 빌리되, 복귀 뒤 현재 token을 다시 읽어 반납한다. 실제 반납 후 current/next+80만 지우고 immediate 사본은 보존한다. 서버 시각 등록도 Zone을 설치한 경우에만 실행한다.

이어서 소비 표시→Renderer→PlayerKnown0→UI2→현재 벽시각+10 기한→즉시 인자20/State8 요청을 수행한다. UI 복귀 뒤 현재+84를 다시 읽는다. 복구는 savedGame/현재 Fort 선택/복구 진행 창, 일반 경로는 현재 서버일 때 실제 밀도 난수와 같은 군도 전역을 갱신한 뒤 Chat 두 채널/연결 진행 창을 선택한다. 마지막은 전투 팔레트다. 모든 예외는 앞선 실제 쓰기와 미반납 소유권을 남긴다.

모듈 자체는 State7을 확정하거나 State8에 접속하지 않는다. 별도 검사에서 실제 `RawLocalMissionState.pollStarting`이7을 확정한 다음 즉시8의 접속 요청/다음9를 예약함을 확인했다. 접속 장치의 호출을 관측했으며 TCP 연결/Ready 완료로 세지 않는다. 현재 본체는 동기 장치 계약이며 비동기 listener/serve의 완료 인계는 c2b2의 별도 연결 조건이다.

## 실제 CPP/JS 대조

CPP 관측기는 원문 `RawCampaignSession.cpp` 전체를 그대로 포함해 컴파일한다. 빌드 디렉터리의 검사 전용 헤더에서 접근 지정자 `private:`만 `public:`으로 바꿔 실제 생성자/Impl/Login에 접근하며, 수집기가 원문과 지정자 외에는 같은지 확인한다. 제품 헤더/본문은 수정하지 않는다. 실제 Client/Player 초기화·일반 Session 생성자·Login 생성자/수신 등록·장기 Zone 장부/Clock/옵션을 사용하고, 등록 대여는 실제 전체 Session을 대상으로 한다. UI·listener/serve는 호출과 명시 예외를 관측하는 외부 경계다. Client::Run·게임 창·소켓·파일 저장은 실행하지 않는다.

44개 사례는 client/호스트·벡터/Native Zone·simul·복구, 잘못된 부모/현재 상태/소비/모드·Zone 표식/짧은 물리/미소유 token, 선택된 장치 누락/중간 예외, 설치 중 현재 token 교체/다른 취소 token·Renderer 뒤 서버 역할/현재+84 변경과 즉시 요청 중복을 포함한다. 서버가 아닌 경우의 잘못된 밀도 옵션은 읽지 않는 것도 확인했다. 서버가 선택한 밀도 오류의 부분 접두는 별도 JS 집중 검사로 확인했다.

입력과 결과의 State720BYTE·Player1620·동맹324·이름64·Core10/장부144/캐시10·옵션87·Zone8·시간 표본2240BYTE 전체, 시계/권한·Player·군도·난수·진행 상태와 요청/남은 소유 token을 마스킹 없이 비교했다. 호출 순서와 예외 종류도 일치한다. JSONL SHA-256은 `086316119472663da469b08c529b09bc5ffaad31c79f00ebd949dd46a30888d7`이다. 실제 전체 Session 등록 대여로 강화한 최종 수집에서도 같은 관측 바이트를 얻었다. 기존 fixture·원본/CD는 수정하지 않았다.

```powershell
cmake -S elecpj/tools/general-battle-begin-oracle -B elecpj/out/e1767-oracle -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1767-oracle --config Release --parallel 1
node elecpj/tools/general-battle-begin-oracle.mjs elecpj/out/e1767-oracle/Release/general-battle-begin-oracle.exe 새JSONL
node --test elecpj/tests/general-battle-login-begin.test.mjs
```

관측기는 개발용 콘솔 도구이며 배포판에는 포함하지 않는다. 수집기는 신규 출력 경로만 허용하고 CPP/실행 파일/DLL·접근 공개 헤더·관측/재생 도구 해시를 남긴다. LF를 고정한 proof 소스는 현재 바이트도 검사하며 CPP 원문 해시는 빌드 출처로 보관한다.

## 검증과 수정 기록

Node26 집중51/51(5.1026643초), Node22 집중51/51(24.590372초), 관련200/200(19.893091초), Electron lint를 통과했다. 직접 물리/부분 실패 검사6개와 CPP44사례·해시 검사1개를 합친 집중 수다. 공유 웹 소스·제품 진입점/번들은 바뀌지 않았다. 최신 번들은 E1766의 웹5,923,091바이트·Electron6,774,045바이트다. 최종 대응표/웹 분리·밀도12/12(15.8369436초)도 통과했다.

첫 집중5/6에서 client 장면에 서버 권한이 남은 입력을 찾아 명시 false로 맞췄다. CPP와의 첫 전체 대조에서는 JS 시험 장면에 Client의 자기 동맹 입력이 빠져 이를 명시했다. 비서버가 잘못된 밀도 옵션을 읽을 것이라 가정한 검사도 선택 관문에 맞춰 수정했다. 모두 시험 입력/기대 교정이며 제품 처리의 관문을 완화하지 않았다. 관측기의 멤버/생성자 인수 오기도 실제 owner 형식으로 교정했다.

정기 전체의 최신 근거는 Electron E1765의1,141/1,141, 웹 Node26 E1764·Node22 E1760의 각7,171이다. 다음 정기는 모두 E1768이다. 이 단위는 공격·사제 포획/희생·승리나 실제 두 앱 Start 검증을 포함하지 않는다.
