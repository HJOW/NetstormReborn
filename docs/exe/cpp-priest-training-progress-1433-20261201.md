# 사제 훈련 1·2단계 완료 기록 보완 — cpppj1433

2026-12-01 사용자가 webpj의 사제 훈련 첫 두 단계 클리어 표시 누락을 제보하고 cpppj도 점검·수정하도록 요청했다. 작업 PC와 마지막 디컴파일 PC는 모두 **HJOW-Athlon**이다. 이번에는 기존 소스와 배포 대본을 사용했으며 재디컴파일·디컴파일 결과 변경은 없다. dotnetpj는 다른 세션의 작업 범위이므로 수정하지 않았다.

공식 목록 `offical2`는 `Donebc1menu76`·`Donebc2bridging76`을 조회한다. 첫 단계 `bc1menu76`의 일반 `AI2~7PriestCaptured` 분기에는 다음 훈련으로 가는 버튼만 있고 완료 기록 명령이 없다. `AI1TempleDead`의 비밀 발견 경로에만 기록이 있어 일반 포획으로 통과하면 표시가 남지 않는다. CPP도 같은 대본을 그대로 표시하므로 이 누락을 공유했다.

두 번째 `bc2bridging76`의 성공 안내에는 원래 `Done{mission.fileName}=1`이 있다. webpj의 해당 안내 직접 호출에서는 저장 성공을 확인했으므로 사용자 제보 전체를 재현했다고 보지 않는다. 다만 CPP가 읽을 수 있는 구판 이름 `BC1Menu`·`BC2Bridging`은 이 명령이 공식 목록과 다른 완료 키를 만들 수 있다. 구판 이름과 현재 언어 본문에서도 공식 키를 보장하도록 첫 두 단계의 성공 기록을 함께 보완했다.

`MissionScript::Section`에서 실제 존재하는 성공 본문에 다음 명령을 덧붙인다. 본문을 읽기만 해서는 설정을 쓰지 않으며 실제 Tell의 기존 Config 명령·설정 저장 경로가 기록한다.

| 미션 이름(대소문자 무시) | 성공 섹션 | 공식 완료 키 |
| --- | --- | --- |
| `bc1menu76`, `BC1Menu` | `AI2PriestCaptured`~`AI7PriestCaptured` | `Donebc1menu76` |
| `bc2bridging76`, `BC2Bridging` | `AI2PriestCaptured`, `Succeeded` | `Donebc2bridging76` |

명령 태그와 본문 사이에 줄바꿈을 추가하지 않아 태그 제거 뒤 기존 배치를 유지한다. 브리핑·시간 초과·실패·데모 사건·다른 미션·없는 섹션은 바꾸지 않는다. 기존 2단계 대본의 완료 명령도 유지하며 같은 값의 재기록은 기존 설정 처리에 맡긴다. `originals`·`originalCD`·공통 번역 자료는 수정하지 않았다. 원본의 누락을 보완하는 **11.01의 의도적 변경**이다.

검증 결과:

- Release 제품 `NetstormCpp`와 `netstorm_config_path_load_tests` 빌드 성공. 초기에는 새 코드의 `OriginalText.h` 포함과 검사 코드의 필수 Config reader 인자가 빠져 컴파일이 실패했고 두 누락을 교정했다. 원시 빌드 로그는 아래 폴더에 보존했다.
- 관련 집중 검사 **41/41 통과**. 성공 사건·구판 이름·대소문자·현재 언어 본문, 조회만으로 설정을 쓰지 않는 점, 브리핑/실패/다른 미션 유지와 기존 Config/파일 선택을 검사했다.
- 격리 사용자 루트의 실제 제품 GUI 3회 모두 종료0. 첫 두 미션의 시작 상태에서 성공 안내를 검사 명령으로 호출하여 `mission_progress`가 각각0→1이 되는 것을 확인했고, 새 프로세스에서 Campaign ▸ Priest Training을 열어 첫 두 항목의 완료 표시를 확인했다. 실제 포획·자연 완주 검사는 아니다.
- 테스트 자료는 `assets/game-data`, 저장은 Git 제외 `extracted/cpp-priest-training-1433/user-en`을 사용했다. 실제 사용자 저장 폴더는 사용하지 않았다. 원본 1,392파일의 전후 SHA-256이 모두 같았다.

로컬 원시: `extracted/cpp-priest-training-1433/`의 입력 TSV·보고서·BMP·표준 출력/오류, `extracted/cpp-priest-training-1433-build*.log`, `extracted/cpp-priest-training-1433-tests.log`. 제품은1433이며 EXE SHA-256은 `d4cbf8a3b35c241ff86f69505f5a837aa9a36762e60af109d048200173cb1d40`이다. 기존 최신 배포 ZIP1431에는 이번 수정이 아직 포함되지 않는다.

기존 플레이에서 누락된 완료 기록은 추정 복구하지 않는다. 다음 성공 안내부터 공식 완료 키를 기록한다. ‘비밀’ 스테이지의 자연 완주는 이번 수정의 검증 범위가 아니다. webpj는 별도 E1505에서 같은 정책을 이식·검증한다.
