# 실제 세 Client 지형 캐시의 C++ 대조 (E2034, 2026-12-12)

E2033 두 실제 TCP 세 Client 관측에서 각각 최초 `RawTerrainStamp.frameAt` 직전의 CRT·게임 난수 상태와 좌표를 가져왔다. 독립 C++ 관측기는 같은 상태와 좌표를 실제 `RawTerrainStamp::FrameAt`에 전달하고 생성된 99개 `TerrainStampState` 값과 호출 뒤 CRT 상태를 출력한다. C++ 지도와 타입/프레임 표는 캐시 생성에 필요한 합성 입력이므로 이 실행의 프레임 결과나 실제 맵 생성 순서는 비교하지 않는다. 생성·Pop·지역 훅은 호출되면 시험을 실패시킨다.

여섯 실제 입력 각각의 C++ 99개 캐시와 CRT 종료 상태가 실제 JS 관측과 모두 같았다. C++ 결과는 [고정 TSV](../elecpj/tests/fixtures/three-terrain-cache-cpp-e2034.tsv)로 보존했고, 보존 관측에서 원래 입력·결과를 다시 추출한 Node26·22 집중 검사는 각 5/5, Electron lint 통과다. 원본 C++ `RawTerrainStamp.cpp` SHA-256은 `dfc8be87fcbeeec6f4de5a8c9024dbe31a48e3ae024f31c9fe59a60f4925bd0e`다. 실제 C++ 라이브러리를 링크했으며 게임 창과 원본 실행 파일은 열지 않았다.

이는 같은 CRT 입력의 캐시 알고리즘 대조다. 같은 조건의 C++ 전체 지형 장면, 최초 CRT 상태가 선택된 실제 호출, 캐시가 같아도 남는 예측 프레임 차이와 장기 결과는 여전히 남는다. E2033에서 역산한 후보가 시각 재시드와 부합하더라도 실제 재시드 호출을 관측하기 전에는 원인으로 단정하지 않는다.

```powershell
cmake -S elecpj/tools/three-terrain-cache-oracle -B extracted/new-terrain-oracle -A x64
cmake --build extracted/new-terrain-oracle --config Release
node elecpj/tools/three-terrain-cache-input.mjs | & extracted/new-terrain-oracle/Release/three-terrain-cache-oracle.exe
```
