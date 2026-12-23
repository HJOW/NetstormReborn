# CP1558 — 시험 전용 `test-meta-rig-trace` UI 스크립트 단계 (2026-12-24)

작업 PC HJOW-Athlon. 제품 동작(1555/11.01)은 바꾸지 않는다. 원문 디컴파일·재디컴파일 없음.

## 목적

elecpj EL-9-19(메타 기하/투영·Rig 결선 float 경계)를 실제 실행으로 대조하기 위해, cpppj `Netstorm.exe`가 메타 장면의 CameraRig·IslandRig 필드를 프레임마다 파일로 남기게 했다. 기존 `session-dump`는 Kernel 프로세스와 Pool 슬롯만 담고 Rig 필드는 없다.

## 사용법

`--ui-script` 파일에 한 줄을 넣는다(CLI 전용, `--mcp`에서는 거부).

```
<프레임>	test-meta-rig-trace	<출력 파일 경로>
```

- 그 프레임에 출력 파일을 새로 만들고(머리 `netstorm_meta_rig_trace	1`), 이후 매 프레임 끝(`afterFrame`)에 살아 있는 `NativeCameraRig`·`NativeIslandRig` 마다 한 행을 덧붙인다.
- 행: `rig 프레임 게임시각비트(double 16진) pid 종류(camera|island) form parent 필드hex 부모객체50BYTEhex(섬만)`.
- 읽기 전용 관측이며 입력 큐에 넣지 않는다. 일반 실행·메뉴에는 노출되지 않는다.
- 고정 시각(`--fixed-frame-ms`)과 함께 쓰면 프레임마다 같은 시각 증분이 된다. 이 모드의 CPP는 화면 표시에 묶이지 않아 매우 빠르게 진행하므로 `--frames`를 넉넉히 두어야 한다.

예: elecpj `elecpj/tools/smoke-meta-rig-trace.mjs`가 `90	test-meta-rig-trace	<결과>/cpp-rig.tsv`를 넣어 쓴다(E3003).

## 바꾼 파일

- `cpppj/src/app/main.cpp`: 관측 단계 목록에 `test-meta-rig-trace` 추가, `afterFrame`에서 추적 켬과 행 덧붙임. `client/NativeCameraRig.h`·`client/NativeIslandRig.h`·`o/Kernel.h` 포함.
