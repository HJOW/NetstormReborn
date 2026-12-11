# 세 Native Client 재입장 게임 난수 추적 — E1986

세 실제 Client의 초기 안정화 뒤 원래 호스트를 닫고 원격 Client가 새 World에 입장하는 동안, 그 Client의 기존 `GameRandom.next`·`setState`를 읽기 전용으로 감싸 원래 본문을 그대로 실행했다. 한 관측에서 게임 난수는 `1496109820`에서 시작해 재시드 없이 9,124회 호출 후 `3945892596`이 됐다. 호출 한도·반환·매 호출 후 상태를 [압축 기록](../elecpj/tests/fixtures/reconnect-random-e1986.json.gz)에 보존했다. 호출 위치 관찰에서는 SP 저장소 2,720회, Native Fort CoreData 1,536회, 지형 후보 선택 4,866회, 그 밖 2회였다. 개수는 해당 한 실행의 관측이지 모든 맵의 고정값이 아니다.

같은 초기 상태와 9,124개 한도를 프로젝트 `cpppj/src/o/SpStore.cpp`의 실제 `GameRandom::Next`로 순서대로 실행해 각 반환·상태와 최종 상태가 모두 같음을 확인했다. 기록의 출처는 JS 실제 실행이며 C++가 이 호출 순서를 독립적으로 만들어냈다는 뜻은 아니다. 별도 Electron 회귀 검사는 C++ 대조를 마친 이 실제 입력·결과를 그대로 재생한다. Node26·Node22 각 1/1, Electron lint와 정기 웹 Node26 전체 7,331/7,331(183,299.1946ms, 실패·취소·skip·todo 0)이 통과했다. 추적용 `extracted/lan-battle-reconnect-random-observe-1986.mjs`의 마지막 전체 50BYTE 일치 단언 실패는 유지된다.

C++ 비교 도구는 창을 열지 않는 명령행 검사이며 다음처럼 기록에서 입력을 다시 만들 수 있다(Windows Visual Studio 2022 예):

```powershell
node elecpj/tools/reconnect-random-compare/export-input.mjs > extracted/reconnect-random.tsv
cmake -S elecpj/tools/reconnect-random-compare -B extracted/reconnect-random-build -G "Visual Studio 17 2022" -A x64
cmake --build extracted/reconnect-random-build --config Release
& extracted/reconnect-random-build/Release/random_compare.exe extracted/reconnect-random.tsv
```

처음 임시 CMake 구성에서 MSVC 기본 코드 페이지 때문에 컴파일이 실패해 `/utf-8`을 추가한 뒤 정상 빌드했다. 예측 지형과 SP/Fort의 **전체 C++ 호출 순서 및 입력을 같은 장면에서 생성**해 비교하는 작업과 서버의 나머지 내부값 판정은 남는다.
