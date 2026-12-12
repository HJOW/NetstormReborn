# 실제 덱 난수 호출의 C++ 본문 대조 (E2042, 2026-12-12)

E2041에서 두 독립 실제 TCP 세 Client 전투에 기록된 네 `RawDeckDraw.open` 호출의 직전 게임 난수 상태를 C++ `RawDeckDraw::Open(0)`에 전달했다. 관측된 JS 호출은 `next(10000)`이며 해당 `open` 구현에서 이 호출은 seed가 0일 때 일어난다. C++에는 합성 0 초기화 Deck 352바이트를 별도로 제공하고 게임 난수만 각 관측 상태로 설정했다. 실제 저장 Deck 바이트나 C++ 전체 Fort·전투 장면을 재현한 것은 아니다.

네 입력 모두 C++ Open 뒤 게임 난수 상태가 JS 호출 뒤 상태와 같았고 C++ Deck에 기록된 seed가 JS 난수 반환값과 같았다. 합성 Deck의 open bit도 켜졌다. 결과는 [TSV](../elecpj/tests/fixtures/three-deck-open-cpp-e2042.tsv), 관측 대상은 [E2041](elecpj-three-client-terrain-interval-2041-20261212.md)에 있다. 원본 C++ Deck 로딩의 호출 순서와 전투 지형 전체 출력이 실제 JS 장면과 같은지는 미검증이다.

Release C++ 관측기 빌드 성공, 실제 관측을 읽는 관련 집중 검사 Node26·Node22 각 3/3, Electron lint 통과. 창과 원본 실행 파일은 열지 않았다. 재실행:

```powershell
cmake -S elecpj/tools/three-deck-open-oracle -B extracted/three-deck-open-oracle -A x64
cmake --build extracted/three-deck-open-oracle --config Release
node elecpj/tools/three-deck-open-input.mjs | & extracted/three-deck-open-oracle/Release/three-deck-open-oracle.exe
```
