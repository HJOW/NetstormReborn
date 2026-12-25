# CP1579 로딩 문자·메타 안내·게임 메뉴 복귀

작업/마지막 디컴파일 호스트는 HJOW-Athlon이다. 기존 `extracted/refined/originals/Netstorm.c`를 읽었고 재디컴파일·원문·원본 파일 변경은 없다.

## 수정과 근거

- `ClientMain.cpp`의 시작 로딩 문구는 번역표의 UTF-8을 시스템 ANSI 코드 페이지로 해석했다. `LoadingTextWide`로 UTF-16으로 바꾸고 `GetTextExtentPoint32W`·`TextOutW`에 같은 문자열/코드 단위 수를 전달한다. 배치·여백·전체화면 확대 수명과 영/독/불/서의 Arial 선택은 유지한다. 한국어는 외부 갈무리11 비트맵의 실제 cmap/EBDT 잉크를 정수 확대하고, 일본어는 외부 Noto Sans JP를 private 등록해 일반 굵기400으로 출력한다. 일본어 등록/임시 폰트는 그리기 범위에서 DC의 원래 폰트를 복원한 뒤 반납하며, 폰트 파일이 없거나 등록 실패면 기존 Unicode GDI 경로로 돌아간다. 변환은 GDI 폰트 선택 전에 끝내 잘못된 번역 입력의 예외가 선택 상태를 남기지 않게 했다.
- 원본 HTML `FUN_004c7d40`의 Fit는 보조 창이 없으면 `005ca9cc/d0/d4/d8`의 현재 지도 영역을 기준으로 가로·세로 중앙에 놓는다(`Netstorm.c:159171` 부근). `TryTell`·캡처 안내가 미션 유무로 고정된 전체 화면/85픽셀을 넘기던 것을 `CurrentMapView()`로 통일했다. 메타의 왼쪽 정보 패널과 아래 채팅 줄도 제외된다. 보조 창의 전체 화면 중심 규칙은 기존 Fit가 그대로 처리한다.
- 메타에서 안내를 연 상태의 Esc가 평상시 메타 입력 분기에 먼저 들어가 `ToggleGameMenu`를 호출했다. 실제 Session이 살아 있어도 표시 phase가 Dialog라 `OpenGameMenu`의 선행 조건에서 종료했다. 평상시 메타 Esc 분기를 Mission phase로 한정하여 안내는 기존 `Tell,Blank`로 닫는다. `Blank`와 자연 창 닫기 동기화도 실제 `InputSession()`을 인정해 메타 Session이 살아 있는 동안 Mission phase로 복귀하게 했다. `OpenGameMenu`의 잘못된 호출 진단은 유지한다.

## 실제 재현

`python tools/cpp_meta_master_loss_probe.py --output extracted/cpp-ui-1579-before-esc --port 21980 --dialog-menu`는 새 R/두 CPP Client만 시작하고 각각 `NETSTORM_USER_DATA`를 격리했다. 800×600의 링에 두 참가자가 앉은 뒤 주최가 `LeaveBattle,0` 안내를 열고 Esc → (293,8) 상단 클릭을 보냈다. 수정 전 주최는 Esc 때 `게임메뉴의 현재 실제 Session 없음`으로 종료1, 상대는 종료0이었다. 안내는 실제 `ConfirmRetreat`의 Depart Battle 창이다. 제보의 문구와는 다르지만 같은 실제 메타 Session/HTML/ESC/상단 메뉴 경로를 지난다.

첫 두 준비 실행(`-before`, `-before-valid`)은 도구가 CPP에서 지원하지 않는 `key esc`/`key escape` 이름을 사용해 종료1이었다. 이 둘은 제품 재현으로 세지 않는다. 유효한 세 번째 실행은 CPP의 `esc` 동작을 사용했다.

## 검증 상태

수정 후 첫 유효 GUI(`extracted/cpp-ui-1579-after`)는 두 Client가 정상 종료0이었다. 안내는 화면 전체 중심(400,300)에서 실제 지도 `(175,0)-(800,504)`의 중심에 해당하는 `(488,252)`로 이동했다(실제 프레임 정수 반올림). 다만 도구가 상단(293,8) 클릭으로 게임 메뉴 막대가 열릴 것으로 기대했는데, 실제로는 `QueryLeaveChalBattle` 안내가 다시 열렸다. 이 도구 기대 오류 때문에 첫 수정 후 묶음은 `passed:false`로 보존했다.

최종 메타 묶음은 `python tools/cpp_meta_master_loss_probe.py --output extracted/cpp-ui-1579-after-query --port 22380 --dialog-menu`다. 처음부터 실제 `Tell,QueryLeaveChalBattle` 안내를 열고 Esc → 상단 클릭 → 같은 안내 재표시 → Esc → 평상시 Esc를 실행한다. 최종 `meta-open`의 `game_menu_bar` serial681·활성1, 두 Client 종료0·`passed:true`를 확인했다. R 서버는 도구가 소유한 프로세스만 마지막에 종료했다.

첫 여섯 언어 로딩 관측(`extracted/cpp-ui-1579-loading`)은 모두 실제 로딩 두루마리를 관측하고 종료0이었다. 한국어는 UTF-8 깨짐이 없어졌지만, 기존 Arial의 일본어 글리프 폴백은 読/込를 사각형으로 표시했다. 이 육안 관측을 근거로 위의 외부 CJK 로딩 폰트 연결을 보충했다. 최종 폰트 보완을 포함한 제품을 다시 링크한 뒤 `extracted/cpp-ui-1579-loading-final`에서 여섯 언어를 새 사용자 폴더로 각각 실행했다. 모두 실제 로딩 두루마리와 문구를 캡처하고 정상 종료0이었다. 한일 최종 화면은 다음과 같다.

- 한국어: `extracted/cpp-ui-1579-loading-final/korean/02-loading.png` — 갈무리11의 `불러오는 중` / `잠시 기다려 주세요`.
- 일본어: `extracted/cpp-ui-1579-loading-final/japanese/04-loading.png` — Noto Sans JP의 `読み込み中` / `しばらくお待ちください`, 사각형 글리프 없음.
- 영/독/불/서: 같은 최종 경로의 `02-loading.png`. 첫 Unicode 출력 제품과 우하단 텍스트 마스크 SHA-256이 각각 일치해 기존 Arial 표시를 보존했다.

`tools/cpp_loading_screen_smoke.py`의 `api`·`observe`·`scroll_bitmap`을 재사용한 명시 실행기는 `extracted/cpp-ui-1579-loading-run.py`다. 원본 리소스147은 읽기만 하며, 게임은 `assets/game-data`와 언어별 격리 `NETSTORM_USER_DATA`로 실행한다. 캡처기는 자기 PID의 실제 client DC 픽셀만 읽고 자기 창에 정상 종료 메시지를 보낸다.

외부 폰트 없는 사본(`extracted/cpp-ui-1579-fontless`)도 한일 두 번 모두 실제 로딩 관측·정상 종료0이었다. EXE와 게임 자료를 저장소 fonts 검색6단계 밖의 새 깊은 경로로 복사하고 번역표만 제공했다. 원래 fonts 파일을 옮기거나 숨기지 않았다. 이는 파일 누락 시 종료하지 않는 fallback 검사이며, 빠진 폰트의 일본어 글리프 표시 품질을 보장하는 결과는 아니다.

메타 UI는 마지막 CJK 로딩 폰트 보완 전 제품에서 확인했고, `UberGump.cpp`와 입력 도구는 이후 바뀌지 않았다. 마지막 제품의 전체 CTest는 상위 마감 단위의 결과를 따른다. 텍스트 수치·이미지/실행 파일 해시는 [결과 JSON](cpp-ui-followups-1579-20261226-results.json)에 있다. 원시 BMP/PNG·로그는 Git 제외 `extracted/`에만 보관한다. 자연 전투/희생·실물 LAN·전체 화면 문자의 품질 검증은 이 단위의 범위가 아니다.

## 지원 안내 마지막 절 경계 보완

CP1576의 중단 변경을 최종 검토하면서 기술 지원 절이 파일 마지막에 있고 다음 절이 없으면 새 정규식이 본문을 교체하지 못하는 경계를 찾았다. 줄 단위로 다음 절 앞까지 소비하되 개행 없는 EOF 본문도 포함하도록 교정했다. 기존 여섯 언어·대본/팁 표지·반복 적용 불변과 EOF/바로 다음 절의 LF·CRLF6경계를 포함한 RetiredSiteText4/4가 통과했다. 원본 파일은 바꾸지 않는다.

최종 결합 소스의 주 CTest는5,567/5,567·실패 체크0·종료0(342.24초)다. 원시 로그와 배포 검증은 CP1580에서 최종 기록한다.
