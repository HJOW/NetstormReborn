# WB04-E1605 첫 Edit 이관 계측 — EL-EDLOAD-1

2026-12-02 HJOW-Athlon·Windows x64·Node26.13.0에서 [E1604](webpj-menu-loading-entry-1604-20261202.md) 다음 단위를 진행했다. 실제 게임 창을 열지 않고 제품과 같은 `EditorCatalogDevice.list`·`EditorCatalogWorkspace.enumerate`·보호 파일 장치를 실행했다. 사용자 저장소는 각 측정 폴더의 빈 `UserData`다.

## 측정

현재 코드로 Windows x64 패키지를 새로 만들었다. `elecpj/out/e1605-package/build-ojfae6/Netstorm-win32-x64`의 `resources/app/main`과 실제 `editor-host.cjs`를 직접 require했다. 개발 설치 입력은 `originals`, 패키지 입력은 `resources/editor-maps`다. 측정 시점 패키지는 이관 배치 변경 전의 E1604 코드이며 이식 자료/파일 형식은 동일하다.

| 입력·요청 | 전체 목록 | enumerate | 실제 복사 | 복사 수/바이트 | 표시 후보 |
| --- | ---: | ---: | ---: | --- | ---: |
| 개발 첫 요청 | 10.002초 | 4.247초 | 0.616초 | 433 / 1,808,534 | 432 |
| 개발 두 번째 | 8.159초 | 1.137초 | 0 | 0 / 0 | 432 |
| 개발 장치 재시작 | 5.845초 | 1.157초 | 0 | 0 / 0 | 432 |
| 패키지 첫 요청 | 9.013초 | 3.940초 | 0.488초 | 433 / 1,808,534 | 432 |
| 패키지 두 번째 | 5.705초 | 0.843초 | 0 | 0 / 0 | 432 |
| 패키지 장치 재시작 | 5.638초 | 1.030초 | 0 | 0 / 0 | 432 |

전체 시간에서 enumerate를 뺀 나머지는 Fort 메타 읽기/분류·행 생성 등이다. 실제 copyFileSync만의 시간은 전체 멈춤의 일부다. **직접 원인은 동기 목록 IPC에서 최초 복사·파일 경로 확인·목록 분류를 모두 수행하는 것**이다. 따라서 복사 전에 로딩창을 출력하고100% 뒤에도 분류 완료까지 유지해야 한다. 두 번째 이후 로딩창 생략은 계약대로 유지한다. 위 시간은 이 PC의 관측값이며 보장 시간이 아니다.

초기 개발 측정은 웹/GUI 전체 검사와 겹쳐42.842초였으므로 표는 검사 종료 뒤 다시 잰 결과다. 최초에 골랐던 E1525 ZIP에는 아직 Edit 맵 폴더가 없어 그 측정은 실패로 남겼고, 새 패키지의 실제 모듈/자료로 대체했다. 도구는 잘못된 입력 경로를 먼저 거부하고 정상 빈 맵 폴더는 장부 부재 그대로 세 요청 모두0개로 처리한다.

## 보존과 후속 기반

- 개발 입력1,392파일·패키지 맵 입력1,017파일의 경로/크기/SHA-256이 전후 같았다. 두 입력의 복사 결과433파일과 전체432행의 값·순서도 서로 같았다.
- 각 입력의 두 번째/재시작 뒤 작업본의 전체 파일 해시와 장부 바이트가 첫 결과와 같았다. 다른 절대 루트의 장부 identity는 같은 바이트라고 주장하지 않는다.
- `needsImport(pattern)`는 현재 source의 장부 미완료 항목만 판정한다. 완료 삭제를 복구하지 않고 기존 대상 등록·Pending 복구는 필요 대상으로 본다. 판정은 기존 lease/손상 검증을 유지하며 복사/장부 등록을 하지 않는다.
- `importSteps(pattern)`는 같은 OS snapshot·복사 순서·배치를 유지하며 실제 복사4개마다, 마지막 잔여에서도 양보한다. 기존/Pending/완료/디렉터리는 분모에서 제외한다. 완료·생성기 return·복사/게시 실패 모두 기존 부분 장부/최초 오류를 보존한다. 기존 동기 enumerate에는 진행률 사전 열거를 추가하지 않았다.
- 제한된 이관 IPC 검증기를 준비했다. 아직 main/preload/UI에 연결하지 않았으므로 제품 첫 Edit 표시는 EL-EDLOAD-2에 남는다.

집중18/18(기존 workspace9·신규 배치6·IPC3), Electron 전체346/346(227.837초, 실패·취소·미실행0), lint/경계/대응표를 통과했다. 최초 lint의 finally 직접 throw는 정상/취소/실패 공용 반납 함수로 옮겨 오류 우선순위를 유지한 뒤 통과했다. 웹 공유 소스/번들·fixture·원본/CD·AGENTS·README 개요는 변경하지 않았다.

## 재현

```powershell
node elecpj/tools/measure-editor-import.mjs <새 결과 폴더> originals
node elecpj/tools/measure-editor-import.mjs <새 결과 폴더> <패키지>/resources/editor-maps <패키지>/resources/app
```

원시 결과는 Git 제외 `elecpj/out/e1605-final-{development,package,empty}/report.json`, 최초 계측은 `e1605-measure-*`, 전체 검사 로그는 `e1605-tests.log`에 있다. 새 측정 도구는 기존 출력 폴더를 덮지 않는다. 장치 재시작은 같은 프로세스에서 dispose 후 새 장치를 만드는 검사이며 실제 게임 프로세스 재시작·첫/두 번째 클릭·번역·오류 창 정리는 EL-EDLOAD-2에서 별도로 검증한다. 게임 전투·승리 검사는 수행하지 않았다.
