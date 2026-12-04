# E1741 — 같은 Client의 Multiplayer Options 창

EL-9c3c1의 창 공장·Attach·Handle·Refresh를 이식했다. 원천은 `RawMenuMultiplayer.inc`(`f7ed546a396ebd7b6e533bb2912f4faca8f7073c`)와 `MultiplayerOptionsWindow.h`(`3ca2516bdd0425bfcfc9c3e8e8f6d912a08bfa94`)다. 같은 자연 Client의 지연 `multiplayerWindow()`와 메뉴 facade의 Show/Refresh가 기존 HUD·문자·팔레트·시계·입력을 빌린다. 생성자와 공장 조회만으로 창·World·소켓·다음 상태를 만들지 않는다.

제품 메뉴 State6, Fort/이름/서버 선택과 실제 Connect/Cancel/실패 부모는 c3c3~4, 전체 NativeFortSnapshot의 NoWorld 저장 어댑터는 c3c2에 남는다. 이 창의 action은 그 부모가 제공할 실제 효과를 받는 경계이며 접속 성공을 합성하지 않는다.

## 생성·현재 조회·입력

최초 TextEntry 장치의 시각을 창 할당 전에 검사한다. 원문 크기 순서로 실제 장식·한 줄 문자·TextEntry·돌 버튼을 만들며 루트 VT `00515c88`, 명령61을 보존한다. 숨은 Entry도 원문처럼 VT 문자열의 첫3BYTE `88 5c 51`, 최대 길이41로 생성하지만 트리에 부착하지 않는다. 내부 편집 자식도 생성되므로 이후 표시 자식의 상대 serial 순서를 보존한다. 돌 버튼의 기본 문자 문맥 꼬리는 RawButtonControls처럼 `1/1`이다.

각 Attach에서 250×145와 현재 자식 크기로 배치한다. 번역 후 현재 Fort/플레이어/서버 값을 읽고 첫 `%s`에 문자열을 그대로 넣는다. Fort 표시 뒤 다시 현재 Fort를 읽어 설정 callback에 전달한다. 네 행·화살표·하단 버튼은 기존 Move/MoveRelative를 사용하며 float32 저장 폭과 높이의 정수부를 유지한다. 현재 Unnamed의 C문자열·ASCII 대소문자 비교 뒤 이름 선택을 요청한다. TCP/IP 화살표는 비활성화하고 Sub ID는 선택된 special 조회에 따라 표시한다.

Handle은 사건 하위26비트와 실제 자식 serial을 사용한다. 선택0~2는 action 후 기본 Help로 전달하고 프로토콜·Sub ID는 효과 없이 소비한다. Connect/Cancel은 action이 정상 복귀한 뒤 Kill한다. 실패한 action 뒤 창은 살아 있다. c8/6d 사건과 Refresh는 Push 후 같은 위치에 다시 Attach하므로 자기 형제 링크를 만들지 않는다. 숨은/부분 생성 자식까지 같은 Client가 소유하며 최종 반납 뒤 늦은 API 요청을 거부한다.

## 독립 CPP 관측

CPP의 실제 RawMenuControls.cpp를 직접 컴파일하고 기존 netstorm.lib의 RawButtonControls·GameAssets·FontStore·Gump 공장을 사용했다. 원본 archive는 읽기 전용이며 Arial과 실제 게임 팔레트/그림을 사용한다. 콘솔에서 빈 실제 화면 루트에 공장·공개 Show/Refresh/Handle만 실행한다. 게임 Run·게임 창·소리 재생은 실행하지 않는다. 시각/해제 입력/음향 callback만 정지된 장치로 제공하며 계산 결과는 제품이 정한다.

37사례/629행에서 루트와 자식15개의 존재·VT·flags·depth·secondaryDepth·alignFlags·명령·상대 생성 serial·좌표/크기/scale/base 크기의 float32 비트·부모/자식/형제 역할·문자 문맥8DWORD를 대조한다. 숨은 Entry의 실제256BYTE CopyText 결과와 maxLength/multiline도 비교한다. 호스트 토큰은 링크의 역할로, serial은 루트 기준 차이로만 정규화한다.

정상·640×480/1024×768/1280×720·800·960·1024, Unnamed/대소문자/NUL, special 생략/표시, 다른 번역, 호출 중 현재 Fort 변경, 반복 갱신, c8/6d, 두 창, 네 선택/Connect/Cancel/Sub ID/다른 serial/상위 사건 비트, action 실패/재진입, 번역 서식·현재 값·설정·번역기·action·시각 누락을 포함한다. 번역/현재 조회/설정/action trace와 부분 생성 상태도 CPP 출력 그대로 비교한다.

```powershell
cmake -S elecpj/tools/native-multiplayer-options-oracle -B elecpj/out/e1741-multiplayer-options -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1741-multiplayer-options --config Release
node elecpj/tools/multiplayer-options-oracle.mjs elecpj/out/e1741-multiplayer-options/Release/multiplayer-options-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/multiplayer-options-cpp-20261205.tsv`와 `.tsv.json`이다. SHA-256은 `3b7a2f92baa8c178038d857d05d3c00aa02d7edea39ae924a966593cd3c039ea`다. stdout의 LF 정규화와 실제 CPP/자산/라이브러리/EXE/DLL·수집기·독립 입력/빌드 해시를 기록했다. 새 fixture만 쓰며 수집 뒤 입력을 바꾸지 않았다. 수집 소스와 checkout의 LF를 고정했고 현재 해시도 일치한다. 기존 fixture·원본/CD·CPP 제품 소스는 수정하지 않았다.

## 자연 Client와 검사

실제 일반 Fort 준비로 World가 없는 앱에서 기존 HUD의 같은 Root/공유 문자/모달에 연결했다. 현재 Fort 변경 뒤 Refresh, 실제 Input Route와 자식 serial을 통한 이름 선택/취소, Kill 뒤 Cleanup, 같은 State next 보존과 최종 Client 반납을 검사한다. 노드의 Kill 비트는 `10000`, 파괴 중 비트는4로 구별한다.

최종 집중2/2(3.8412246초), Node22 집중1/1(5.2395111초), 대응표/경계6/6(3.0648166초), lint를 통과했다. CPP 프로브 최종 빌드는 경고/오류0이다. Electron renderer/host 빌드는 각각42.207/10.900초에 성공했고 번들은6,342,330BYTE다. 정기 Electron 전체955/955(535.8770884초)도 통과했다. 실패·취소·미실행·todo는0이며 기존 Client/메타·편집·설정·저장·소켓·배포 경계의 연관 검사도 전체에 포함된다. 무거운 전체와 실제 창 시험은 병행하지 않았다. 다음 Electron 전체는 E1744다.

대응표는211행 port98/adapt25/partial5/todo70/skip12/-1이다. mp74행은 port18/adapt3/partial2/todo51이며 다른 분류는 그대로다. 웹 경계57파일/직접 throw29곳·15파일도 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 다음 웹 전체는 E1744 Node26→Node22다. 공격/포획/희생/승리 시험은 이번 창 단위의 대상이 아니다.

Git 제외 로그는 `elecpj/out/e1741-{cpp-configure,cpp-build,cpp-raw,focused,natural-client,node22,map,lint,build,electron-full}.log`다.
