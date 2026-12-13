# 타이틀 후반 시각 호출의 원인 판정 (E2203)

E2202의 순소비 차이3건을 실제 호출자별로 판정했다. **빠진 조회가 모두 메뉴 뒤에 있는 것은 아니었다.** JS 대조 앱은 장면 음악3조회와 메뉴 구성1조회를 생략했고, 시작 옵션 차이로 복구 확인1조회를 추가했다. 4건 누락−1건 추가가 최종3건 차이를 만들었다. 전체 프레임/전송은 계속 미완료다.

선택적 `LAN_SCENE_RECORD_TITLE_CALLERS` 검사 빌드는 제품 `ClientTitleBitmaps.cpp` 사본의 실제 `RunTitleBitmaps` 정상 반환 뒤부터 첫 BeforeInput까지 조회마다 호출 스택을 읽는다. 시작의 수억 반복은 스택을 수집하지 않는다. 같은 시각 반환값·관측 순번·ASLR 독립 이미지 상대 주소를 기록하고 첫 입력 경계에서 정상 마감한다. 제품 CPP 파일·시계·난수·게임 상태는 수정하지 않았다. 옵션 기본값은 꺼짐이고 같은 시각/프레임 관측이 없으면 구성에 실패한다. `/MAP`은 검사 빌드에만 만든다.

HJOW-Athlon에서 새 `extracted/e2203-title-callers-live/host/UserData`로 실제 C++ 한 창을 실행했다. 기존 수집기의 ScenePeer와 같은 화면/WelcomeGiven/ID/Fort 설정을 사용했고, 타이틀 자연 만료→메인 메뉴 관측→정상 Quit만 수행했다. 전투·편집기 배치는 하지 않았다. 종료0이고 제품/원본/CD·실제 사용자 저장 경로를 수정하지 않았다. 실행본 SHA-256은 `e06596ac85a104326116a138786b3bc51bf790403f6bd98120d84d8e28572c92`이다.

| 실제 C++ 제목 후반 순번 | 호출자 | 조회 수 | E2202 JS 경로 |
| --- | --- | --- | --- |
| 1·6 | 생산 패널 구성 | 2 | 있음 |
| 2·7 | Chat/TextEntry 구성 | 2 | 있음 |
| 3·4·8 | SceneMusic::Start(첫 Request 포함) | 3 | no-audio 대조에서 없음 |
| 5·9 | CleanupStateWorld | 2 | 있음 |
| 10~13 | EditorLocalTransport::Initialize/Open | 4 | 있음 |
| 14 | Tell(Blank)→Compose→RawButtonControls::SetControls | 1 | 없음 |
| 15 | ResetAmbientSoundDeadline | 1 | 있음 |

C++는 총15건이며 모두 실제 밀리초 조회다. JS의 12건 호출 스택을 별도로 `extracted/e2203-js-callers.log`에 수집해 대조했다. JS 쪽에는 위11건과 startupStateCheck의1건이 있다. 복구 확인 차이는 실제 C++ 자료의 시작 설정과 달리 대조 앱이 setup.cfg 기본1을 쓴 탓이다. C++가 최초 이관한 설치 자료 `d/options.cfg`는 2026-11-22 작성된175BYTE 파일이며 `startupStateCheck=0`, `intro=0`이다. 같은 파일 사본을 보존했고 E2199 세 저장 cfg에서도 startupStateCheck0을 교차했다. 복구 확인 기능을 제품에서 끄라는 판정이 아니라 **대조 입력에 같은 초기 cfg를 사용해야 한다는 판정**이다.

원시 호출자15건·해당 스택의 링커 기호43개·초기 options.cfg·각 해시/실행본 해시·원천 해시는 [독립 fixture](../elecpj/tests/fixtures/cpp-title-callers-e2203/manifest.json)에 보존했다. 전체 MAP의 SHA-256도 기록했다. 새 fixture는 Git 줄바꿈 변환에서 제외해 Windows 재체크아웃에서도 원시 해시를 유지한다. 이 자료는 E2199 시각/패킷을 대체하지 않는 별도 원인 관측이다. 파서는 정상 마감·호출/위치 순서·종류·주소와 기호 순서를 검증하며 잘린 자료/변조를 거부한다.

처음 VS2022 도구 체인을 선택한 빌드는 기존 netstorm.lib의 새 STL 심볼과 맞지 않아 LNK2019/LNK2001로 실패했다. 기존 E2199 빌드와 같은 VS2026/MSVC19.52를 사용한 새 디렉터리 빌드는 성공했다. 최초 Python 드라이버의 하이픈 파일명 import 오류도 실제 프로세스를 실행하기 전에 고쳐 importlib로 기존 수집기를 읽었다. 실패를 성공 수집으로 합산하지 않았다.

Node26/22 호출자 집중 각2/2, Electron lint·대응표228행·공유 경계57파일/throw28곳·diff 검사 통과. 정기 웹 Node22 전체7,346/7,346(215,861.743ms, 실패/취소/skip/todo0)도 통과했다. 현재 주기는 Electron2/3·웹 Node26 2/4·Node22 0/8이다. 제품/공유 웹 소스와 번들은 이 단위에서 변경하지 않았다.

다음은 같은 초기 cfg를 사용하고, 장치 출력 비활성 중에도 선택/기한을 유지하는 실제 SceneMusic 수명을 연결하며 Blank 메뉴 구성 조회를 원래 위치에 연결하는 작업이다. 이후 기존 E2199 세 기록의 첫 입력 경계0/2/1부터 다시 대조한다. 호출을 임의 소비하거나 성공/ACK/난수 값을 주입하지 않는다. 전체 LAN Session/슬롯·Deck·다른 Factory·재접속 복원은 남는다.
