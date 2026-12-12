# 실제 빈 Fort 덱 입력의 C++ 로드 대조 (E2045, 2026-12-12)

E2044 관측에 선택된 Deck stream 소비 전후 위치를 추가했다. 독립 TCP 세 Client 실행 두 회에서 전투 Deck 여섯 개는 모두 slot1·2·3의 `00`, 초기 위치0·끝1·용량1이었고, 실제 접근은 위치 `0→0`, `0→1` 순서였다. 같은 입력·선택 직전 게임 난수를 C++ `LoadFortDeck`과 `RawDeckDraw::Open`에 넣자 여섯 건의 접근 순서·최종 위치가 같았다. 원격 Client 네 건은 JS 관측에 남은 실제 덱 열기 난수 결과와 C++의 종료 상태·seed도 같았다. 호스트 두 건은 긴 구간의 관측 상한으로 해당 난수 호출이 빠졌으므로 결과를 비교하지 않았다.

관측기는 실제 Deck stream 바이트·slot·난수 상태만 사용하고 manager·Deck 포인터는 합성 토큰으로 연결했다. 빈 입력에서 접근이 실제로 일어난 것을 근거로 fullDeck을 0으로 두었으며 TypeNames·생산 갱신은 선택된 외부 훅으로 대체했다. 따라서 실제 Player·변환표·갱신의 전체 효과나 항목 있는 Deck, C++ 전체 전투 장면을 비교한 것은 아니다. 다음은 이 남은 전체 장면을 같은 조건으로 비교해야 한다.

실제 관측은 [Node26](../elecpj/tests/fixtures/three-deck-load-e2045-node26.json.gz)·[Node22](../elecpj/tests/fixtures/three-deck-load-e2045-node22.json.gz), C++ 결과는 [TSV](../elecpj/tests/fixtures/three-deck-load-cpp-e2045.tsv)다. 세 Client 실제 TCP 시험 Node26·22 각 1/1, 계측 없는 기본 Node26 1/1, 관련 집중 각 3/3, Electron lint, Release C++ 관측기 빌드 통과. 창과 원본 실행 파일은 열지 않았다.

```powershell
cmake -S elecpj/tools/three-deck-load-oracle -B extracted/three-deck-load-oracle -A x64
cmake --build extracted/three-deck-load-oracle --config Release
node elecpj/tools/three-deck-load-input.mjs | & extracted/three-deck-load-oracle/Release/three-deck-load-oracle.exe
```
