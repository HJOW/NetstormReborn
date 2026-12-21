# Capture 실제 명령·WebM 저장 검증(E2855)

EL-9-72를 완료했다. D-EL-8의 WebM 유지 결정을 적용한 새 Windows x64 ZIP에서 실제 Netstorm.exe를 실행하고, 캠페인1-1의 일반 입력 큐 `0200009Dh`와 실제 Begin Capture 단추로 녹화했다. 사용자 자료는 `extracted/elecpj-capture-2855-runtime-r6/UserData`로 격리했고 OS 음량은 변경하지 않았다.

| 실제 경로 | 결과 |
| --- | --- |
| BeginCapture → 시작 → Capture 종료/저장 | VP8 1024×768·75프레임·3.614초, Opus 48kHz 2채널·비영 PCM, 1,009,651바이트 |
| 같은 녹화기 재시작 → 인자1 종료/저장 | 64프레임·2.500초·비영 게임 소리, 877,055바이트 |
| 실제 인코더 선행 종료 → 다음 Capture의 저장 | 50프레임·2.064초·비영 게임 소리, 779,494바이트. 다시 열기/취소해도 중복 파일 없음 |
| 인코더 생성자 예외 | 생성된 실제 영상/소리 트랙 반납, 상세 오류 파일 로그와 닫을 수 있는 오류 창, 파일 추가 없음 |
| 오류 창 닫기 → 재녹화 → 게임 종료 | 녹화 상태에서 실제 stop 사건과 모든 트랙 ended, 미완료 파일 저장 없음, 프로세스 정상 종료0 |

페이지/console 오류0·외부 HTTP 요청0이었다. 게임 소리 출력 gain은 시작/종료 전 모두1이고 AudioContext는 실패 후에도 running이었다. 실제 PCM peak/RMS를 확인했으며, 사람의 청취 품질이나30분/256MiB 한도 도달을 이번 시험으로 주장하지 않는다. 선행 종료는 실제 MediaRecorder.stop 입력이며 한도 경과를 위조하지 않았다. 공격·포획·희생·승리·편집기 배치는 실행하지 않았다.

첫 관측에서는 두 문제가 검증 도구에 있었다. Playwright CDP의 기본 다운로드 설정이 실제 Captures 대신 임시 경로를 사용했으므로 `noDefaults:true`로 앱의 기존 다운로드 정책을 유지했다. 또한 MediaRecorder WebM은 컨테이너 Duration이 없을 수 있고 무음 구간에는 소리 패킷이 없을 수 있다. 실제 영상 패킷 시각과 비영 PCM으로 검사를 교정했다. DOM stop 리스너 사이의 microtask보다 실제 Track.stop 뒤를 관찰하도록 수정했다. 제품의 다운로드 보안·저장 위치·미디어 결과를 대체하지 않았다.

그 뒤 r5에서 실제 제품 결함을 찾았다. Capture가 보내던 일반 Warning은 캠페인에서 억제되어 인코더 오류가 화면에 나타나지 않았다. 공통 Warning 규칙은 유지하고 Electron 전용 `capture-failure-dialog.js`의 고정 안내/닫기 단추를 추가했다. 여섯 언어를 지원하고 원시 예외는 HTML에 삽입하지 않으며 기존 renderer 파일 로깅에 남긴다. 새 ZIP의 r6에서 실제 표시·OK 닫기·재녹화까지 확인했다. 원래 Client 종료의 비동기 반납 순서는 이번 실제 실행에서 성공했으며 별도 변경하지 않았다.

배포 소스는 기준 커밋 `eecf58a8d`에 E2855의 미커밋 Capture 오류 UI 변경을 적용한 작업 트리다. `source.json`에 두 제품 파일의 SHA-256을 남겼으며 깨끗한 기준 커밋만으로 만든 산출물이라고 표시하지 않는다.

- ZIP: `extracted/elecpj-capture-2855-package/Netstorm-11.01-win-x64-2855.zip`,315,143,941바이트·2,252항목.
- ZIP SHA-256: `9df2809a48c7b79f8f4266edb145087e790f6ba6ca8a79d9586fc8742dc33a96`.
- EXE SHA-256: `9c3f651dd0d5d4de21583b8a9fcc3e75e0936b6f9b4a2efbf8e4c106649ecf39`.
- 기존 패키지 검증기의 실행명/아키텍처·아이콘·버전·외장 글꼴·전 자산 검증 통과. 동봉 renderer/host5파일은 현재 빌드와 일치.
- 집중15/15(새 오류 본문7·기존 Capture4·다운로드/기술 도움말4), Electron host/map5/5, 웹 공유 관문12/12, Electron lint·양쪽 배포 빌드·대응표/분리 경계 통과.

재실행은 `node elecpj/tools/smoke-capture-command.mjs <압축 해제 폴더> <새 결과 폴더>`다. 원시 실패 r1~r5와 최종 r6의 PNG·사용자 로그·실제 WebM·JSON, 패키지/검사 로그는 `extracted/`에 보존했다. [집계](elecpj-capture-runtime-2855-20261221.json)에 최종 실제 보고와 배포 정보를 담았다. 비회귀 단위 누계는 Electron2/3·Node26 2/4·Node22 8/8이므로 다음은 Node22 정기 전체다.
