# E1763 — 일반 전투 로그인 완료 규칙

EL-9e1a `RawOrdinaryBattleStart`를 이식했다. 같은 현재 Core·Player/옵션·owner·스펠 전역과 실제 효과를 받아 일반 완료 규칙만 수행한다. Native 로그인/State7의 제품 caller는 EL-9e1c2에 남긴다.

## 근거와 참조

`cpppj/src/o/RawOrdinaryBattleStart.cpp/.h`의 공개 생성자/Run과 `RawCampaignSessionLogin.inc::InitializeGeneral`을 대조했다. CPP 파일의 마지막 커밋은 `a60d547f01624fca845988ada2219aca7edb3226`이다. 전투의 savedGame/mission 선택과 실제 전송/Session 수명은 바깥 부모가 맡으며 이 모듈은 별도 성공값·World·소켓·난수를 만들지 않는다.

Player9×180BYTE·옵션87BYTE의 span과 함수 묶음은 생성 시 값 사본으로 고정하고, 스칼라 전역은 getter/setter로 현재 참조를 유지한다. Core는 원문 각 위치에서 같은 장치를 다시 호출한다. 첫 상한 비교의 추가 getter, 세 번째 조회와 네 번째 조회의 서로 다른 값, 최종 쓰기 주소를 합치지 않는다. 이 차이는 단순 `min(Core+1,32700)`로 바꿀 수 없다.

Core 작성 뒤 현재 templateOwner로 Fort를 통지하고 현재 battleOwner로 상태9를 보낸다. server의 미도착 판정은 subscriber/+60만 사용한다. 각 송신 뒤 다음 Player를 다시 읽으며 중간 효과로 바뀐 옵션/server도 후속 선택 위치에서 읽는다. 스펠은 현재 비관전자 수+3·원문 `MAKEING` 로그·게임 시각+180을 보존한다. 팀은64DWORD 지역 중복표와 행→열/단방향·대칭 관문 뒤 실제 입력 요청만 호출한다.

## 독립 CPP 관측

수정 없는 CPP 구현을 관측 probe와 직접 컴파일했다. GUI/게임/Session·소켓·기존 게임 실행 파일과 라이브러리는 실행/링크하지 않는다. 공개 생성자/Run25사례는 전체 Player1620·옵션87·Core64BYTE, 현재 전역/예약의 double 비트, 모든 getter/효과의 순서, 예외 종류와 실패 전 부분 효과를 기록한다.

사례는 client/server·전투/비전투, Core32700/65535·다른 주소/WORD 감김, owner/server/다음 Player·옵션 변경, 로그/게임 시각 뒤 예약 덮어쓰기, 팀 요청 뒤 현재 자료, 장치 누락/짧은 Core/표/옵션·하위 실패, 생성 뒤 외부 span/함수 교체와 같은 객체의 반복 Run을 포함한다. JS는 CPP가 기록한 명시 입력/외부 효과를 재생하며 기대 결과를 JS로 계산하지 않는다. 비영 byteOffset의 부분 뷰도 전체 CPP 결과와 양쪽16BYTE 보호 구역을 대조한다.

초안25사례 일치를 확인한 뒤 새 JSONL로 고정했다. 원문 SHA-256은 `7ca8814aa3c89cafa24c5d8d6dd1faa2ca76ea54ff40e6a16d425e91e4543093`이다. 관측 도구/외부 효과 입력을 LF로 정규화하고 다시 컴파일·관측해 전체 JSONL BYTE 동일성을 확인한 뒤 해당 빌드의 출처 메타데이터를 고정했다. 원시 CPP 소스 해시는 컴파일 출처로 보존하며 다른 OS의 CPP 체크아웃 CRLF/LF를 제품 차이로 세지 않는다. 관측/재생 도구는 `.gitattributes`의 고정 LF와 직접 해시로 검사한다. 기존 fixture·원본/CD·CPP 제품 소스는 수정하지 않았다.

개발 도구 실행 방법은 다음과 같다. 관측기는 별도 개발용 콘솔 실행 파일이며 배포판에는 들어가지 않는다. 출력 파일은 기존 파일을 덮지 않는 새 경로만 허용한다.

```powershell
cmake -S elecpj/tools/ordinary-battle-start-oracle -B elecpj/out/e1763-oracle -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1763-oracle --config Release
node elecpj/tools/ordinary-battle-start-oracle.mjs elecpj/out/e1763-oracle/Release/ordinary-battle-start-oracle.exe 새JSONL
node --test elecpj/tests/ordinary-battle-start.test.mjs
```

## 검증과 경계

Node26 집중27/27(0.1830189초), Node22 집중27/27(0.296105초), 현재 Core 저장/갱신·동맹 입력·GameAux/전투 옵션·Player 초기화·대응표/경계·웹 분리 관련37/37(4.6558884초)을 통과했다. lint와 제품 빌드(렌더러48.190초/호스트11.902초)도 통과했다. Native caller가 아직 연결되지 않아 렌더러 번들은 E1762와 같은6,770,353BYTE다. 공유 웹 소스/번들은 바꾸지 않았다.

대응표211행은 port101/adapt25/partial5/todo67/skip12/-1이며 mp는 port20/adapt3/partial3/todo48이다. 정기 Electron 전체는 E1762의1,049/1,049를 유지하고 다음은 E1765다. 다음 웹 Node26/22 전체는 각각 E1764/E1768이다. 실제 GUI·전투·공격/포획·희생·승리는 이 단위에서 수행하지 않았다.

Git 제외 로그는 `elecpj/out/e1763-{configure,cpp-build,cpp-build-lf,draft-compare,focused,node22,related,lint,build}.log`다. 다음 구현은 EL-9e1b의1a/1b 상태 시작 수신이다.
