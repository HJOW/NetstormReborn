# Fort의 cpppj ↔ Electron 교차 열기 — WB04-E1602

Electron이 실제 편집 중 Hard 다리를 삭제하고 Save as한 E1601의 `deletedbridgecopy.fort`를 현행 cpppj 실행 파일에서 열었다. 같은 cpppj 편집기의 Game ▸ Main Menu/Yes로 저장하고 다시 열었으며, 그 저장본을 실제 Electron 편집기에서도 열었다. 양방향 모두 전체7,269개 자산의 TYPE·owner·float32 좌표와896개 다리의 owner·좌표·프레임이 일치한다. SID 번호는 파일 재설치 때 다시 배정될 수 있어 비교 키로 쓰지 않았다.

`elecpj/tools/smoke-fort-cpp-cross.py`는 원본 자료를 전용 Game 폴더로 실제 복사한다. 원본 실행 파일과 다른 loose Fort는 복사하지 않는다. 현행 `cpppj/build/bin/Release/Netstorm.exe`만 실행하며 `NETSTORM_USER_DATA`도 출력 폴더 아래로 격리한다. 입력 Fort의 형제 english를 그대로 복사하고 새 사용자 CustomMaps에 생성된 저장본을 다음 Electron 검사에 전달한다. 시험 전후 모든 originals 파일의 SHA256과 입력 Fort의 SHA256을 비교해 변경 없음을 확인했다. 원본 실행 파일은 실행하지 않았다. HJOW-Athlon의 AGENTS 창 실행 예외를 적용했다.

실제 CPP 결과 `elecpj/out/e1602-cpp-first/report.json`:

- 실행 파일 SHA256: `e15abefe57f84b104ff4fbe85c06c40d47fcbd96c5a111fe8a1a1b2009b7deb6`.
- 입력 Fort:6,605바이트, SHA256 `2a169dc19cc8dd0cf3c91fed507a8bf08f324c8b64a317ab5e509c27957d381e`.
- CPP 사용자 저장본:6,605바이트, SHA256 `4c070920f089ab71fcde1a579c2a01521dd1bd2625526c6df06d3e746bc908d7`.
- 22.384초·종료0, 실제 진입55프레임/저장 후 재진입175프레임에서 Editor 설치/표시·7,269객체·896다리를 확인했다. 전체 파일 바이트가 같다고 판정한 것은 아니다.

`elecpj/tools/smoke-editor-menus.mjs --cross`는 위 보고서의 실제 두 파일을 독립 UserData로 복사하고, 실제 목록에서 ElectronCross와 CppCross를 순서대로 선택한다. 각각40자연프레임 뒤 CPP의 실제 World 보고와 대조하며, Game ▸ Main Menu/No로 정상 반납한다. 최종 `elecpj/out/e1602-live-final/report.json`은 두 파일 모두 전체 자산/다리 일치, State4/next0, 반납 후 World/대여/Guide/음악 정리를 확인했다. 요청367개·외부HTTP0·페이지/console 오류0·Node API undefined다. CPP 두 설치와 Electron CPP 저장본의 PNG를 육안 확인했다. 이는 정지 픽셀 오라클·전투 완주 검증은 아니다.

첫 Electron 비교는 내부 ProcessForm의 겹치는 바이트까지 좌표로 해석해 실패했다(`e1602-live-first`). 검사 도구를 CPP Report와 같은 실제 `RawSurfaceWorld.objects()` 조회로 고쳤고 최종 양방향 전체 비교로 해소했다. 제품 소스나 슬롯은 수정하지 않았다. 운영 소스/번들은E1600과 같으며 웹 번들도E1599의5,910,721바이트다.

Electron 전체337/337(182.963초, `extracted/webpj-e1602-electron-tests.log`)·전체 lint/최종 도구 lint·대응표/웹 경계 검사를 통과했다. 전체 fail/cancel/skip0이며 새 단위 테스트는 추가하지 않았다. 운영 소스를 바꾸지 않아 빌드는E1600 산출물을 사용했다. 재현 명령은 아래와 같다.

    python elecpj/tools/smoke-fort-cpp-cross.py --output elecpj/out/새로운-CPP-결과 --fort elecpj/out/e1601-live-final/UserData/CustomMaps/d/deletedbridgecopy.fort
    node elecpj/tools/smoke-editor-menus.mjs elecpj/out/새로운-Electron-결과 --cross elecpj/out/새로운-CPP-결과/report.json

 이 단위 뒤 사용자의 요청으로 goal을 일시 중지한다. 캠페인2-4·2-5·3-1의 사용자 직접 완주 기록(E1550)은 그대로 유지한다. 나머지 편집 배치/이동·섬·다른 TYPE 명령·Test Battle·시나리오 UI·Yes 재접속/LAN 등은 미완료다.
