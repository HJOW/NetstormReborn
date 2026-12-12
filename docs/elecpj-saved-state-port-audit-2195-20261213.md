# 저장 계층 두 대응표 행 판정과 실제 C++ checkpoint 교차 (E2195)

`EL-9e2d`와 저장 계층 `EL-9e2`를 마쳤다. `SavedStateFiles.cpp`·`SavedStateFileWrite.cpp`는 E1781의 파일 본문 뒤 checkpoint 제품 부모가 남았다는 메모로 partial이었다. 제품 부모는 E1859~E1890에서 연결됐고 실제 두 창 재접속은 E2018/E2020에서 확인했으므로, 현재 코드·소비자를 재감사하고 실제 C++ 저장 파일로 추가 검증한 뒤 두 행을 **adapt**로 판정했다. C++ 제품1465 `e2b0cf431` 기준으로 elec·base·status·메모를 갱신했다. 전체 재접속 복원·메타 장면은 EL-9e3·EL-9d에 계속 남긴다.

- `SavedStateFiles`: 원문 이름 고리→사용자 `Saves/!state.dat`, 실제 읽기/쓰기/삭제·한글 경로·readonly/오류, Native 삭제와 `.lan` 거래 잠금·checkpoint 소유권/Reset All 반납을 보호 host로 연결한다. C++ 설치 경로 fallback과 CRT doserrno/errno 직접 노출은 Electron 호스트 계약으로 적응한다.
- `SavedStateFileWrite`: mode2/create1·w+b·두 이름 고리·65개 순차 쓰기·짧은 쓰기/ferror/close 결과·976바이트 관찰과 guard·재진입/반납을 보존한다. FILE 포인터·Win32 TLS는 제한된 preload/IPC의 숫자 대여 ID와 호스트 오류로 적응하며 렌더러에 Node API를 주지 않는다.

기존 C++ 교차 도구에 `client-captured`와 `client-captured-wrong`을 추가했다. 실제 파일의 선언에서 전투 ID·세 광고 경로를 읽어 두 Client에 같은 입력을 제공하며, 잘못된 ID 사례만 다른 비영 ID로 바꾼다. Native 이미지·원문 파일·성공 결과는 바꾸지 않는다. 기존27사례에 실제 C++ 세 창의 초기 불완전 자료 정상 선언/ID 거절6사례와 주기 저장 정상/ID 거절6사례를 더해 총39사례를 대조했다.

| 실제 C++ 파일 | host | peer | remote |
| --- | ---: | ---: | ---: |
| 초기 E2193 Native reader 반환 | 0 | 0 | 0 |
| 초기 저장의 로그인 중 표지 | 0 | 1 | 1 |
| 12초 자연 대기 뒤 표지 | 0 | 0 | 0 |
| 주기 저장 Native reader 반환 | 211032 | 211025 | 211025 |

초기 host는 참가자가 하나뿐이고 초기 두 피어는 로그인 중 표지1이므로 원문 reader가0을 반환한다. C++/JS의 전체 출력은 처음부터 같았으나 검사 도구가 새 사례도 `-ok` 이름·합성 시각123456을 쓸 것으로 가정해 실패했다. 이를 실제 입력별 기대 반환값으로 교정했고, 초기 자료를 성공 복원으로 바꾸지 않았다.

완성된 저장도 비교하려고 수집기에 `--steady-seconds`(기본0·0~30초)만 추가해 실제 OS 시간으로12.263초 기다렸다. 세 C++ 창은 원래 소켓/프레임·10초 저장 주기로 진행했고, 세 주기 저장은 모두976바이트·로그인 중 표지0이며 CPP/JS에서 위 시각으로 복원됐다. 새 파일과 원시 수집 결과는 [fixture](../elecpj/tests/fixtures/cpp-lan-checkpoint-e2195/manifest.json)에 보존했다. 초기 E2193 fixture는 변경하지 않았다.

39사례마다 반환값·거절/준비 여부·복원 owner/subscriber·Player1,620바이트·Core144바이트 전체·이름 고리·오류 안내 한 번 소비를 C++와 비교한다. 실제 자료12사례에서는 세 꼬리 DWORD·세 번째 광고 경로·pending Fort와 이전 handle의 NUL 앞 문자열도 추가로 비교한다. 다른 ID 거절은 Native 반영 전 기존 상태를 유지한다. Writer의 실제 파일 관문·관찰/guard·삭제 거래·서버 장애 저장·Client reader 집중47사례도 별도 검증했다.

Node26/22 교차 각39사례·집중 각47/47·대응표4/4·Electron lint·대응표228행·공유 경계57파일/throw28곳이 통과했다. 두 행 판정 뒤 집계는 port120·adapt30·partial11·todo54·skip12·-1이다. 정기 Electron 전체3,336/3,336(231,966.8416ms) 뒤 웹 Node22 v22.23.3 전체7,344/7,344(222,736.0217ms)를 순차로 완료했다. 두 전체 검사 모두 실패·취소·skip·todo0이다. 웹 소스·번들과 게임 제품 코드는 변경하지 않았다.

사용자가 진행 중인 단위 마감·문서 반영·커밋 뒤 목표 일시 중지를 요청했다. 이 단위로 저장 계층을 마치고 다음 작업은 시작하지 않는다. 재개 번호는 E2196이며 전체 회귀 주기는 Electron0/3·웹 Node26 2/4·Node22 0/8이다. 같은 조건의 전체 C++↔JS 장면 대조와 나머지 재접속·메타 작업은 [현행 인계](../LEFT_JOBS.webpj.md#next)의 미완료 상태를 유지한다.

실제 대기 수집은 세 종료0·네 선택 포트의 TCP listener/UDP endpoint0이었다(`extracted/e2195-os-ports.json`). 원본/CD·실제 사용자 폴더·C++ 제품 소스/라이브러리는 변경하지 않았다. 나머지 Client 교차는 새 OS 임시 루트에서 창·게임 루프·네트워크 없이 수행했다.

```powershell
cmake -S elecpj/tools/recovery-record-cross -B extracted/new-recovery-cross
cmake --build extracted/new-recovery-cross --config Release
node elecpj/tools/recovery-record-cross/run.mjs extracted/new-recovery-cross/Release/recovery_cross.exe
```

실제 대기 자료 재수집은 E2194 검사 실행본과 `capture-cpp-lan-scene.py ... --steady-seconds 12`를 사용하며 AGENTS.md 실행 확인/호스트 예외를 따른다. 이 파일 계층 판정은 같은 조건의 C++↔JS 전투 전체 슬롯이나 MOD 재접속 완료를 뜻하지 않는다.
