# CPP·Electron 복구 기록과 Native 이미지 교차 — E1989

실제 CPP `LanRecoveryStore`·원문 Native 976바이트 writer와 Electron `lan-recovery-store.js`가 상대가 만든 파일을 읽는 명령행 교차 검사를 추가했다. 각 실행은 새 OS 임시 디렉터리만 사용하고 종료 후 그 디렉터리만 정리하며 창·게임 루프를 열지 않는다.

- CPP 실제 writer/Store가 만든 Ordinary·LanEmpty·LanMods 세 기록을 Electron이 읽고, CPP와 Electron이 반환한 Native 이미지와 캡슐 전체 바이트를 비교했다. CPP MOD 캡슐은 Electron의 실제 정적 패키지 검증기와 신뢰 API/수학 자료로도 해독했다.
- 같은 실제 CPP Native 이미지에 Electron이 게시한 Ordinary·LanEmpty·LanMods 세 기록을 CPP Store와 Electron Store가 읽고 전체 이미지·캡슐 사본을 비교했다.
- Absent·Legacy 및 pending, Native hash 불일치, 기록 digest 손상, 미완료 `.lan.next`, 캡슐 MOD 선언 불일치의 다섯 차단 결과도 양쪽에서 같았다.

Node26·Node22에서 교차 스크립트가 각각 모두 통과했고 Electron lint가 통과했다. `LanRecoveryStore::Read`는 캡슐의 header/digest/MOD 선언만 확인한다. 현재 전투/경로 불일치 및 전체 MOD 재검증의 Client 판정은 다음 단위에 남는다. 두 제품의 실제 GUI·네트워크 전투를 실행한 결과는 아니다.

재실행은 현재 Windows `cpppj` Release 정적 라이브러리와 **같은 MSVC 도구 버전**으로 한다. 기본 라이브러리 경로는 `cpppj/build/lib/Release`이며 다른 위치는 `-DNETSTORM_CPP_LIB_DIR=...`로 지정한다.

```powershell
cmake -S elecpj/tools/recovery-record-cross -B extracted/recovery-record-cross -G "Visual Studio 18 2026" -A x64
cmake --build extracted/recovery-record-cross --config Release
node elecpj/tools/recovery-record-cross/run.mjs extracted/recovery-record-cross/Release/recovery_cross.exe
```

첫 임시 빌드는 기존 `cpppj` 라이브러리(v145)와 다른 VS 2022(v143)로 링크해 실패했다. 프로젝트와 같은 VS 2026으로 다시 구성한 뒤 정상 빌드하고 양쪽 Node에서 검사를 통과했다. 도구의 C++ 쓰기 모드는 명시한 빈 디렉터리만 허용한다.
