# E1753 — NoWorld State와 실제 파일 저장 통지

EL-9c3c2d2의 현재 State Notify를 같은 실제 Client/Template와 보호 사용자 파일 장치에 연결했다. `NativeFortNotify.changed`와 facade의 `notifyFortTemplate`는 순수 State view를 사용하며 World/loaded·모드·미션 상태를 바꾸지 않는다. 전체 Fort/Battle/Current 부모(d3)는 아직 미완료다.

## 현재 헤더와 정책

원래 Notify의 manager0 선행 물리 관문, 현재 이름 첫 BYTE/점 진단, 현재 mine/transient 재조회와 자연 반환, 현재 미션 진단, manager 재진단과 header16 저장 억제 순서를 유지한다. 이미지/파일은 실제 저장이 선택된 뒤에만 연결한다. manager를 저장 진입 때 고정하며 이미지 callback이 슬롯을 바꿔도 그 manager의 이름/서명/섹션과 파일을 사용한다.

이미지는 저장 억제 여부와 관계없이 먼저 생성한다. 완료 뒤 현재 readOnlyForts DWORD·현재 battleOwner·동일87BYTE 옵션의 숨김9BYTE를 조회한다. Native 이미지 진단3종은 Template.cpp 0xda·Datamanager.cpp 0xbe·memstream.h 0x24에 연결했다. 기존 이미지/파일 부모의 현재 이름 두 번 조회, 이미지 포인터/길이 캡처·정상/예외 반납과 파일 꼬리 보존을 사용한다.

readOnlyForts는 CPP Client와 같은 장기 DWORD다. 생성 시0이며 옵션 해석 때 signed ReadInt 결과의 비트를 저장하고 설정이 없으면 이전 값을 보존한다. 기존 `client.optionsInterpreted` 확장 지점에 연결했으며 저장할 때 설정을 새로 해석하지 않는다. 보호 파일 callback은 실제 선택된 permissions/writeTemplate만 기존 preload/main 통로로 전달한다. 생성/억제 중 루트 조회나 파일 접근을 앞당기지 않는다.

## 공개 CPP와 실제 디스크 대조

실제 NativeFortSnapshot.cpp와 공개 NotifyNativeFortTemplate, CampaignTemplateStorage/EditorFiles를 콘솔 프로브에서 사용했다. 독립 소유 manager0/2와 빌린 통지 슬롯1·정의된35섹션/State28BYTE를 입력했고 별도 `elecpj/out/e1753-files/고유번호/사례` 안에서만 파일을 생성했다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았으며 게임/GUI/음향은 실행하지 않았다.

35사례/385행은 정상/읽기 전용/숨김·owner0/8/9와 읽기 전용의 owner 범위 단락, header16·mine/transient/진단 후 해제, 미션/진단 예외/현재 미션 해제/manager0/진단 후 교체, 점 이름/교체/예외/현재 mine 해제, UTF-8 한글 파일명·기존4096BYTE 꼬리·디렉터리 대상 쓰기 실패, type256/진단 복구·이미지 중 읽기 전용/숨김/owner/슬롯/이름 변경,70000BYTE 섹션의 부분 실패와 슬롯0/9를 포함한다.

전체 실제 파일 BYTE·세 헤더/manager 정체성·서명/current/원문 UTF-8 이름·진단 trace·현재 정책/숨김 표·정상 반환 여부를 대조했다. JS에서 독립 메모리 파일 장치는 실제 writer가 낸 이미지만 저장하며 이미지를 다시 만들지 않는다. 언어별 호스트 예외 문구는 같다고 판정하지 않고 실패 여부를 대조하며 명시 관측자 예외는 문자열도 같게 비교한다. 미초기화 힙 마스크는 없다. 수집 전 소유 manager를 해제한 잘못된 관측 입력은 수정한 뒤 최종 fixture를 새로 수집했다.

fixture `elecpj/tests/fixtures/native-fort-notify-cpp-20261205.tsv`의 SHA-256은 `39817ed4ea8b017fd4805938c0b02a3a2566da7fcb56f0b706654b792e8cf037`이다. JSON은 CPP/라이브러리/EXE/DLL·프로브/수집기/CMake/입력의 해시를 보존하며 해당 출처와 fixture는 LF checkout을 고정한다.

```powershell
cmake -S elecpj/tools/native-fort-notify-oracle -B elecpj/out/e1753-native-notify -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1753-native-notify --config Release
node elecpj/tools/native-fort-notify-oracle.mjs elecpj/out/e1753-native-notify/Release/native-fort-notify-oracle.exe 새TSV
```

## 실제 Client와 검사

실제 일반 Fort 준비로 NoWorld Client를 만든 뒤 같은 Template를 preload/main 보호 IPC로 저장했다. 현재 State28BYTE·기존 꼬리·현재 Terr19 선택·지연 옵션 해석/저장 억제·같은 옵션의 숨김/해제·원본 경로의 사용자 작업본 매핑/원본 보존·namespace 밖 거부와 World/난수/다음 State 불변, 최종 반납 뒤 API/getter 거부를 확인했다. source 절대 경로는 기존 workspace가 같은 상대 사용자 작업본에 매핑한다. 실제 원본 쓰기로 취급하거나 새 저장 경로 규칙을 만들지 않는다.

집중3/3(3.4512522초), Node22 집중2/2(0.3527008초), lint를 통과했다. 전체 빌드(47.035/12.695초), 관련85/85(27.4953432초), 웹/EL 분리2/2(2.0278081초)도 통과했다. Electron 번들은6,373,240BYTE이며 정기 Electron 전체992/992(467.8290226초)도 통과했다. 실패·취소·미실행·todo0이며 다음 정기 Electron 전체는 E1756이다. 실제 공격/포획/희생/승리는 수행하지 않았다.

NativeFortSnapshot은 전체 Fort/Battle/Current(d3)까지 partial이며 대응표211행(port98/adapt25/partial5/todo70/skip12/-1)과 공유 웹 경계57파일/직접 throw29곳·15파일을 유지한다. 공유 웹 소스/번들은 변경하지 않았다. 웹 최신 전체는 E1752 Node26/22 각7,171이며 다음 정기 Node26은 E1756, Node22는 E1760이다.

Git 제외 로그는 `elecpj/out/e1753-{cpp-configure,cpp-build,pure,focused,node22,lint,build,related,separation,electron-full}.log`다.
