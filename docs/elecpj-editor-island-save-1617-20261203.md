# 추가한 섬의 저장·재열기·cpppj 교차(E1617)

EL-8b4c3을 추가한 섬 저장 왕복(a), 이동/삭제 범위와 수정 왕복(b)으로 나눴다. 이번 단위는 a를 완료했다. 실제 섬 이동/삭제 완료를 뜻하지 않는다.

## 실제 저장 왕복

Electron 실제 목록에서 TEST01을 열고 Edit → Add Island의 후보/미리보기/클릭으로 섬을 추가했다. Done 뒤 실제 Edit → Save as에서 `LiveIslandCopy`를 저장하고 메인 메뉴로 나왔다가 목록에서 다시 열었다. 같은 섬5개·다리897개와 저장 표현의 자산8,796개 TYPE/owner/좌표가 일치했다. Save as는 같은 World를 유지하고 원래 TEST01 바이트를 바꾸지 않았다.

검사 도구는 `smoke-editor-menus.mjs --island-save`다. 처음에는 런타임 전체 객체의 F32 좌표를 저장 후 원문과 그대로 비교해 실패했다. `raw-fort-object-save.js`/cpppj `RawFortObjectSave.cpp`의 실제 저장 규칙을 확인했다.

- raw+40의 bit0/bit3(`&9`)가 있는 객체는 해당 부모의 저장 대상에서 제외된다. 저장 전 TYPE103 지형 장식8개와 TYPE146의3개가 제외됐고, 다시 열면 TYPE103 장식은 없고 TYPE146의3개는 같은 제외 상태였다. 특정 TYPE을 임의로 버리는 대신 원문 상태 비트를 판정한다.
- 위치는 F32를 signed 정수로0방향 절삭한다. 새 사제 TYPE158의 `(40.5,34.5)`가 `(40,34)`로 저장된 것은 원래 형식의 변환이다. 저장/읽기 코드를 바꾸지 않고, 검사 입력을 저장 표현으로 정규화했다.
- 정규화는 최초 추가 전후의 게임 상태를 바꾸지 않으며 아래 독립 cpppj 읽기와 양방향 대조로 보완했다.

최종 보고서는 `elecpj/out/e1617-island-save-normalized/report.json`, 실제 화면은 같은 폴더의 `Island-Saved-Reopened.png`다. 페이지/console 오류0·외부 HTTP(S) 요청0이다.

## cpppj와 양방향 교차

실행 확인 예외 호스트 HJOW-Athlon에서 원본 자료의 별도 사본과 격리한 사용자 루트를 사용했다. 현행 `cpppj/build/bin/Release/Netstorm.exe`로 Electron 저장 Fort를 열고 메인 메뉴 Yes로 저장한 뒤 다시 열었다. 두 번 모두 자산8,799개/다리897개, Editor runtime 정상, 프로세스 종료0(27.586초)이다. 원본 디렉토리 전체 해시와 입력 Fort 바이트도 불변이다.

| 자료 | SHA-256 |
| --- | --- |
| cpppj 실행 파일 | `edc80e754f770ec34f066cb3edc9c4a06593ca008efa20b05acc2f8ed0b0baf1` |
| Electron 입력 Fort | `648715933191ba4203406440379473ad4281ea07ed8db68823083615aa49f076` |
| cpppj 저장 Fort | `36a4fc300ebc2c9b9bc837209ef062e2deb21e6c7784ad3074b2ecda099f0d6a` |

그 다음 실제 Electron 목록에서 Electron 입력본과 cpppj 저장본을 각각 열어 해당 cpppj 설치 결과와 대조했다. 전체8,799개 자산의 TYPE·owner·F32 좌표와897개 다리의 프레임이 두 경우 모두 일치했다. 이 대조는 위 저장 전 정규화와 달리 실제 reader가 설치한 전체 객체를 그대로 비교했다. 픽셀/프레임 시각 동기 대조를 뜻하지 않는다.

근거는 `elecpj/out/e1617-cpp-cross/report.json`과 `elecpj/out/e1617-electron-cross/report.json`이다. cpppj `reopened.bmp`와 Electron 재열기 화면도 확인했다.

`smoke-fort-cpp-cross.py`는 기존896 고정값 대신 선택 인자 `--expected-bridges`를 지원한다. 기본896은 유지하며 이번에는 Electron에서 독립 관측한897을 전달했다.

```powershell
node elecpj/tools/smoke-editor-menus.mjs <새 결과 폴더> --island-save
python elecpj/tools/smoke-fort-cpp-cross.py --output <새 cpp 결과 폴더> --fort <Electron 저장 fort> --expected-bridges 897
node elecpj/tools/smoke-editor-menus.mjs <새 Electron 결과 폴더> --cross <cpp 결과 폴더>/report.json
```

## 검사와 다음 작업

Electron 전체374/374 통과·실패/취소/미실행0(500.623초, `elecpj/out/e1617-tests-full.log`)이다. 최종 lint·Python 구문·대응표210행(todo149/port36/partial3)·경계57파일/직접throw29곳·15파일도 통과했다. 이번 변경은 검사 도구/문서뿐이며 제품 소스·웹/Electron 번들은 바꾸지 않았다.

E1616 정기 웹 Node26은7,135/7,135 통과·실패/취소/미실행0(1,434.161초)로 완료했고 같은 작업에서 Node22를 순차 실행 중이다. Node22는 아직 완료로 세지 않는다.

E1618 후속 확인: 위 순차 Node22.23.5도7,135/7,135 통과·실패/취소/미실행0(1,642.571초)로 완료했다. 현재 진행 중인 검사는 아니다.

다음은 EL-8b4c3b의 실제 지형 이동/삭제 범위와 수정 저장 왕복이다. `UtilityCommandInput::MoveIsland`는 LAN 메타 ChalSailPos 모드6이므로 편집 섬 전체 이동으로 해석하지 않는다. 원본/CD·AGENTS.md·README 개요와 다른 작업의 dotnetpj 변경은 수정/stage하지 않았다.
