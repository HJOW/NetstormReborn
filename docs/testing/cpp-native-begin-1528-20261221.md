# 1528 — Native 시작·활동 방송의 현재 연결 표 적용

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **실제 R 메타에서 들어간 상대가 Starting Game에 남고 체크포인트를 만들지 못하는 문제와 서버 활동 신호 누락을 수정했다.** 최종 두 게임의 시작·상호 heartbeat·저장·재읽기, 부분 적재 중 호스트 상실 뒤 비영 통계 보존을 확인했다. 1526~1527과 합쳐 **CP-MPBUG-4/NB30을 이 로컬 TCP 조건에서 마감**한다. 실물 LAN은 사용자 확인 범위를 유지한다. [결과 JSON](cpp-native-begin-1528-20261221-results.json)

## 원인과 수정

수정 전 실제 호스트의 송신 대여 마스크는4(자기 owner2만 존재), 실제 Registry 연결 마스크는772(owner2·상대8·서버9)이었다. 상대는 Ready를 한 번 받았지만 Begin 방송은 받지 못했다. 호스트는 시작 후반과976바이트 체크포인트를 마쳤고, 상대는 타이머 기한이 남고 복구 저장 허용도0이었다. 양쪽 phase14만으로 전체 시작을 완료로 볼 수 없다.

원문 `004e2e30`은 **현재 Player의 접속 비트 → 현재 실제 연결 존재 → 현재 로컬 제외 → 가상+4 송신** 순서다. `004b61f0`의 Begin은 같은 방송 뒤 시작 표식을1로 쓴다. 현재 클론의 로그인/타이머는 별도 typed 송신 표를 읽었고, 실제 Native 연결이 이 표에 모두 등록돼 있지 않았다. 원문 CD 대응 방송 주소는 `004c0420`이며 순수 대조만 유지했다(CD 실행 복원 보류).

Native 로그인 Ready/Begin은 이미 있는 `RawSurfaceStorage::BroadcastAssetPacket`을 사용하도록 연결했다. 이 장치는 Client의 현재 Player/Registry/Source와 원래 송신 관문을 직접 쓴다. 원래 패킷 바이트를 호출별 mutable 버퍼로 전달하며 새 ACK·연결·Ready 값을 합성하지 않는다. 독립 typed 장치는 기존 `RawBattleBroadcast`를 그대로 사용한다.

서버의64h 활동 방송도 같은 별도 표를 읽고 있어, 시작만 고친 첫 실행의 상대 화면에 Server not responding이 남았다. 활동 방송을 같은 Native 경계로 연결해 최종에는 상대도 수신했다. `RawMissionLogin`·`RawMissionClientPackets`·`RawMissionLoginTimer`·`RawBattleBroadcast` 순수 몸체와 기존 fixture, 패킷 번호/길이/바이트·저장 형식은 변경하지 않았다.

읽기 전용 `raw_login_start`는 **Begin·loginEnd·Session 복구 저장 허용·typed 송신 표 마스크·실제 Registry 연결 마스크**다. Begin은 소비 후0이므로 실제 시작 완료와 구별한다. 보고는 연결이나 타이머를 진행하지 않는다.

## 실제 검증

최종 `health` 실행은 기존 제품 writer로 작성한 호스트11·7·1, 상대13·5·2의 서로 다른 비영 통계/랭크 Fort로 시작했다. 메타 초기 진입 대기만400프레임 늘리고, 방 선택·자기 Ready·Start 사이 간격은 유지했다. 준비·패킷·게임 상태는 실제 입력과 전송으로만 진행했다.

- 두 시작 타이머가 완료돼 loginEnd0·복구 저장 허용1을 관측했다. 호스트 프레임1900/owner2와 상대1870/owner8의 자기 체크포인트는 각각976바이트다.
- 실제 일반 시작의 첫 통계 증가 후 호스트 Core는 `0c000700010000040000`, 상대는 `0e000500020000000200`이다. 현재 Core·체크포인트·디스크 Fort·같은 프로필의 재실행 현재 Core가 일치했다.
- 유한 실행 중 실제 수신64h는 호스트4회·상대12회였다. 상대의4070프레임 화면에서 Starting Game과 Server not responding 안내가 사라진 것도 확인했다. 게임2회와 뒤 재읽기2회 모두 종료0이다.
- 최종 `loss-final`은 실제 Fort1/2·Begin0·로그인14·server/boss1/1 구간에서 소유 호스트만 의도적으로 종료1했다. 이때 복구 저장 허용은0이다. 상대는 정상 종료0, 양쪽 파일/재실행 Core는 시작 전11·7·1과13·5·2로 보존됐다. 두 재읽기 게임도 종료0이며 불완전 `!state.dat`는 생성되지 않았다.

처음 시작 수정 실행은 양쪽 완료/저장을 확인한 뒤 검사 도구의 Fort 끝 검사에서 실패했다. 원본 로더는 정해진35섹션을 읽고 뒤 바이트를 무시하는데, 도구가 뒤 미사용5바이트를 추가 섹션으로 읽었다. 도구는35섹션 각각의 범위를 엄격히 검사하고 꼬리 크기/해시를 별도 기록하도록 교정했다. 실제 자료를 고치거나 삭제하지 않았다. 해당 종료된 실행의 동일 프로필 재읽기도 별도로 통과했고, 최종 `health`에서는 수정된 전체 도구가 재실행까지 통과했다. 준비 전에 방/Ready가 맞지 않았던 재시도도 원시 실패로 보존했으며 통과 횟수에 넣지 않았다.

## 집중 검사와 사용법

Release 게임/서버/집중 대상 빌드 종료0. 원문 대조7/7, 메뉴180/180, 복구13/13은 통과했다. 새 집중 실행 파일의 전체는 **19사례 중17통과·2실패·4실패체크/exit1**이다. `MissionLogin_SelectedModesAndReadyBroadcast`와 `MissionClientPackets_RequiredEffectsAndRegistration`의 같은4메시지가1514 전수 로그에도 있다. 단언을 수정하거나 실패를 숨기지 않았으며 CP-REG-7의 판정 대상으로 유지한다. 전체 CTest의77실패사례/237실패체크는 재집계하지 않았다.

`netstorm_login_start_tests.exe`는 게임 배포판에 넣지 않는 콘솔 검사 대상이다. 인수 없음은 전체, `--list`는 목록, `--filter <부분 이름>`은 해당 사례를 실행한다.

```powershell
cpppj/build/bin/Release/netstorm_login_start_tests.exe
cpppj/build/bin/Release/netstorm_login_start_tests.exe --filter Native
python -X utf8 tools/cpp_native_early_host_probe.py --output extracted/my-new-start-run --port 28380 --seed-forts extracted/cpp-native-early-host-1524/window --setup-delay-frames 400 --complete-battle
python -X utf8 tools/cpp_native_early_host_probe.py --output extracted/my-new-loss-run --port 28580 --seed-forts extracted/cpp-native-early-host-1524/window --setup-delay-frames 400
```

출력은 extracted 내부의 새 폴더다. R과 두 게임의 NETSTORM_USER_DATA는 각 출력 아래 별도 경로이며, 정지/재개/종료는 소유 PID에만 적용한다. 포획/희생·특정 적 공격·승리는 수행하지 않았다. DN/WB/EL 검증이나 구형10.78과의 실제 상호 접속을 완료한 결과는 아니다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·1526/1527 근거 ZIP은 해시 불변이다. 원시170항목은 Git 제외 로컬 `extracted/evidence/cpppj/cpp-native-begin-1528-20261221-evidence.zip`(118,173,884바이트, SHA-256 `60ddf6c2c1ac968db4f09d0da2c9c76df14f945fef027aa1d711a3b998ae11e1`)에 보존했다. Git에는 코드와 텍스트만 반영한다.

제품1528 Netstorm.exe SHA-256 `7347a480b57088b8028daee0058cd773cd9a267fa6b97302bae9795442e201cf`, R.exe `17e1dffd6db85e67eb37d18ce251dcc2f801d44b4c7662f3dc37c48aa9021e59`다. 최신 배포 ZIP1525는 이전 제품이며, 잔여 수정 뒤 최종 CP-ZIP-1에서 다시 만든다. 다음은 CP-MPBUG-5/NB34 원격 HP 표시다.
