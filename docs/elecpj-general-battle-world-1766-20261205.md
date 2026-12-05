# E1766 — 일반 전투 World/owner 준비

EL-9e1c2a의 일반 World 생성자 분기를 명시 설치 확장으로 이식했다. 같은 현재7·Player/Core·표면·난수/SP를 빌리고 첫 파생 모듈 전에 비미션 모드와 현재 이름을 맞춘다. 실제 State7 후반/Zone·Native 로그인/전투 섬·완료와 제품 Start caller는 c2b~d/c3/e에 남는다.

## 근거와 구현

기준은 `cpppj/src/client/RawCampaignSession.cpp`의 `SessionGameplayGlobals`·`Impl` 생성자/GeneralBattle 분기·Template 선택과 `RawCampaignWorldRuntime`의 선택 child다. CPP 생성자 파일의 마지막 커밋은 `798369eb46de2ba2c23119c185804a6c37822863`이다. `UberLan.inc::LoadGeneralBattleWorldBody`가 정리 뒤 만드는 같은 일반 Session에 대응한다.

Electron의 `makeGeneralBattleWorldInstall`이 현재7·준비 대여·비미션/비편집 전투·지연 파일 선택과 이름/복구 표식을 검사한다. 연결색·다리 붕괴의 private editor 별칭도 같은 World의 실제 `configureInstallModes`로 맞춘다. Objects/Finish의 mission/fort/special/chaff를 일반 전투 값으로 설정하고 asset의 현재 localOwner를 읽는다. 이름과 NUL만 복사해 뒷부분을 보존하며, 현재 Core가 같은 Player1+0x6c의10BYTE이고 Core의 Player 포인터도 같은 base인지 확인한다. 생성자는 Template를 Install/Clear하거나 파일을 읽지 않는다.

공유 코어에는 두 일반 확장 계약만 추가했다. 준비된 World가 실제 `createLogin` 공장을 함께 제공하면 로그인 장치를 빌릴 수 있다. 기본 미션은 기존 로그인 객체를 생성한다. 공장의 필수 수명 메서드를 검증하고 불완전한 객체에도 실제 dispose가 있으면 반납한다. 일반 전투의 구체적 모드/이름 정책은 Electron 모듈에 있다.

World 설치의 `existingFort`는 함수 또는 명시 null이다. 일반 Runtime의 child 부재를 null로 전달하면 편집용 child를 생성하지 않는다. 기존의 undefined/잘못된 함수 거부 계약은 유지한다. 일반 전투의 Fort/전투 섬은 후속 Native 로그인 부모에서 적재한다. `createLogin`은 현재 선택 위치에서 c2b~d 미연결 오류를 낸다. 준비된 World를 로그인 완료/loaded로 표시하거나 캠페인 로그인으로 대체하지 않는다.

## 독립 CPP 관측

CPP 생성자 본문을 수정 없이 직접 컴파일하고 현재 실제 하위 라이브러리와 연결했다. 원본 자산은 읽기 전용으로 공유한다. Client 생성자·실제 Player 초기화/Core 선택과 명시 준비 입력 뒤 공개 RawCampaignSession 생성자/소멸자를 호출한다. Client::Run·게임 창·소켓·파일 저장은 실행하지 않는다. 실제 미선택 음향/파일 callback은 호출되면 실패하며 성공 반환값을 만들지 않는다.

24개 사례는 정상·63BYTE 이름·복구 빈 이름/상위 DWORD·좁은 BYTE 이름, 현재6/혼합 모드/미션/편집·파일 장치 누락, 빈/긴/내부 NUL 이름·복구 불일치, 캐시/짧은/NULL/다른 Core, SoundList·초기화 Player 대여 누락과 선행 Fort 이미지 중복을 포함한다.

각 사례는 시작 입력·생성 직후·실제 소멸/실패 뒤의 State720BYTE·Player1620·동맹324·이름64·헤더180·현재 Core/장부144/캐시10, Core alias/폭, 모드·난수4DWORD·분산 저장소의9SP DWORD·pool·generation/대여와 외부 효과/오류 종류를 기록한다. JS는 같은 실제 초기화/할당 owner에 CPP의 명시 입력을 공급하고 완전한 외곽 생성자를 실행한다. 모든 기록 BYTE와 부분 실패를 마스킹 없이 비교했다. private Objects/Finish 모드는 CPP 소스를 근거로 별도 직접 검사한다.

초기 SP 저장소의 미정 입력 때문에 별도 CPP 수집 사이에는 시작 SP가 달랐다. 이 값은 각 행의 실제 입력으로 캡처하고 JS의 같은 분산 저장소에 공급한 뒤 CPP 난수 상태를 복원한다. 해당 행의 생성/반납 사이 SP·난수 보존을 비교하며 미정 값을0으로 바꾸지 않는다. 다른 공개 관측 차이는 없었다.

고정 JSONL SHA-256은 `a10d9d9f1d1cbf6aa438fc0e34b69f766e906ccb6f085980c8de78690aba7c0e`이다. 관측/재생 도구는 LF와 직접 해시로 고정하고 CPP 소스/계열 inc·링크/실행 파일·DLL 해시는 관측 빌드의 출처로 기록했다. 다른 OS의 CPP CRLF/LF 차이는 제품 차이로 세지 않는다. 기존 fixture·원본/CD·CPP 제품 소스는 수정하지 않았다.

개발용 콘솔 관측기는 배포판에 포함하지 않으며 신규 출력 경로만 허용한다.

```powershell
cmake -S elecpj/tools/general-battle-world-oracle -B elecpj/out/e1766-oracle -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1766-oracle --config Release --parallel 1
node elecpj/tools/general-battle-world-oracle.mjs elecpj/out/e1766-oracle/Release/general-battle-world-oracle.exe 새JSONL
node --test elecpj/tests/general-battle-world-install.test.mjs
```

## 검증과 다음 경계

Node26 집중30/30(6.4290613초)·Node22 집중30/30(6.1313358초)을 통과했다. 첫 관련 검사98/99의 child 누락 계약 실패는 undefined 허용을 제거하고 명시 null로 바꿔 교정했으며, 직접 관련34/34(3.3147365초) 재검사도 통과했다. 초기 새 검사에서 Client 정리 hook보다 Session dispose가 늦게 등록된 문제는 대여 반납을 먼저 등록해 교정했다.

CPP 개발 관측기의 첫 준비 입력에서 missionPost를 명시하지 않아 일반 모드 관문이 거부했다. 실제 준비 입력을 기록하도록 수정했다. 소리 프로세스 구성의 필수 함수 표도 미선택 시 실패하는 실제 관측 경계로 채웠다. 제품 생성자·성공값을 바꾸지 않았다.

최종 관련132/132(143.585047초), 별도 경계/대응표·웹 분리8/8(4.2395668초), 양쪽 lint와 운영 렌더러 빌드를 통과했다. 웹 번들은5,923,091바이트(77.047초), Electron은6,774,045바이트(85.277초)다. Electron 호스트 빌드13.548초와 웹 번들 재빌드 바이트 일치1/1(69.0336196초)도 통과했다. 정기 전체의 최신 근거는 Electron E1765의1,141/1,141, 웹 Node26 E1764와 Node22 E1760의 각7,171이며 다음 정기는 모두 E1768이다. 이 단위는 창 없는 생성자 검사다. 실제 대기실 Start·전투·공격/포획·희생·승리는 후속 범위다.
