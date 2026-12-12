# 실제 Fort 재시드 입력의 C++ 난수·캐시 대조 (E2036, 2026-12-12)

E2035에서 실제로 기록한 여섯 Client의 초 단위 시드, 이어진 두 `GameRandom.next` 한도, 첫 지형 좌표를 C++ 관측기에 전달했다. 각 행에서 실제 `RawGameRandomSeed::Reseed`, `GameRandom::Next` 두 번, `RawTerrainStamp::FrameAt`을 같은 순서로 호출했다. 재시드는 CRT·게임 상태를 덮어쓰므로 그 이전 값과 모드는 독립 합성 입력으로 시작했다. 지형 지도와 프레임 표도 캐시 생성용 합성 입력이며 실제 맵 프레임이나 Fort 전체 저장 절차를 실행한 비교는 아니다.

여섯 입력 모두 실제 JS 관측의 게임 시드, 재시드 후 CRT 상태, 두 호출의 반환값·상태, 캐시 생성 후 CRT 상태와 99개 캐시가 C++ 결과와 같았다. 결과는 [고정 TSV](../elecpj/tests/fixtures/three-terrain-reseed-cpp-e2036.tsv)에 보존했다. 보존된 실제 호출을 다시 읽는 Node26·22 집중 검사는 각 5/5, Electron lint 통과다. 게임 창과 원본 실행 파일은 열지 않았다. C++ `RawGameRandomSeed.cpp` SHA-256은 `50bf8f45393e41d6c5e4b34010846b82fd0b6327045eea9238ebc32a8484944e`, `SpStore.cpp`는 `0566deece7680abe4db78789c414b2771dece15c11a843e9df24e9feecf914e4`다.

같은 캐시의 Client 사이에도 남은 예측 프레임 차이, 동일 조건 전체 지형·Fort 생성 순서와 장기 영향은 계속 조사해야 한다. 이 결과는 시드가 다르면 반드시 잘못됐다는 판정도 아니다.

```powershell
cmake -S elecpj/tools/three-terrain-reseed-oracle -B extracted/new-reseed-oracle -A x64
cmake --build extracted/new-reseed-oracle --config Release
node elecpj/tools/three-terrain-reseed-input.mjs | & extracted/new-reseed-oracle/Release/three-terrain-reseed-oracle.exe
```
