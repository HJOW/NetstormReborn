# 길게 누르기 설정의 C++·Electron 파일 호환 — E1922

Electron의 `Saves/options.cfg`에서 길게 누르기 두 설정을 C++과 같은 Config 치환과 정수 문법으로 읽는다. Config 자체의 치환 규칙을 먼저 적용한 뒤 정규화하며, 별도의 `trim()`으로 앞쪽 공백을 지우지 않는다. 그 밖의 설정 읽기 규칙은 유지한다.

파일 저장소에서는 선택하지 않은 두 키를 다른 설정 저장 시 다시 쓰지 않는다. 따라서 키가 없는 상태와 손상되었거나 치환을 포함한 기존 원문을 보존한다. 사용자가 메뉴에서 현재 기본값을 직접 선택하면 값이 바뀌지 않아도 해당 키를 기록한다. 저장에 실패한 선택은 다음 저장 시 재시도한다. 웹 localStorage의 기존 저장 형식과 값 변경 동작은 유지한다.

## C++ 양방향 검사

`elecpj/tools/long-press-cpp-oracle.cpp`는 실제 C++ `Config`, `ParseLongPressConfigInt`, 정규화 함수, `EncodeClientOptions`를 사용한다. `elecpj/tools/long-press-cpp-crosscheck.mjs`는 임시 사용자 디렉터리에서 C++ 파일을 Electron 설정으로 읽고, Electron 메뉴 Tell로 저장한 값을 다시 C++로 읽는다. 0·1·다른 양수, 다섯 시간 선택지, 앞쪽 공백·뒤 글자·범위 초과·치환·무효 시간을 검사한다. 미지 키 보존과 초기화 취소/확정 후 재시작은 별도 검사에서 확인한다.

Windows x64에서 기존 `cpppj/build/lib/Release/netstorm.lib`가 준비된 경우 재현 명령은 다음과 같다. 임시 빌드 경로는 저장소의 Git 제외 경로다.

```powershell
cmake -S elecpj/tools/long-press-oracle -B webpj/extracted/long-press-oracle-repro -G 'Visual Studio 18 2026' -A x64
cmake --build webpj/extracted/long-press-oracle-repro --config Release
node elecpj/tools/long-press-cpp-crosscheck.mjs webpj/extracted/long-press-oracle-repro/Release/long_press_oracle.exe
```

## 검증

- C++ 양방향 교차 검사와 설정·메뉴 집중 검사 통과. 선택하지 않은 원문·미지 키 보존, 기본값 직접 선택, 저장 실패 후 재시도를 추가 검사했다.
- 실제 Electron 창에서 영어·한국어 각각 초기화 취소 시 꺼짐/3000이 유지되고 확인 후 정상 종료·재실행 시 켜짐/1500이 되는 것을 확인했다. 별도 사용자 루트를 사용했으며 페이지 오류와 외부 대화상자는 없었다(`elecpj/out/reset-hF0htW/report.json`, Git 제외).
- 웹·Electron lint, 운영 빌드, 웹·Electron 대응표와 호스트 경계 검사를 통과했다.
- Electron Node 26 전체 3,204/3,204 통과, 실패·취소·건너뜀·todo 0, 665,894ms(`webpj/extracted/elecpj-e1922-full.log`, Git 제외).
- 웹 Node 26 전체 7,288/7,288 통과, 실패·취소·건너뜀·todo 0, 471,152ms(`webpj/extracted/webpj-e1922-node26-full.log`, Git 제외).
