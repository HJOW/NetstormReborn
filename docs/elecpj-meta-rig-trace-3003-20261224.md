# E3003 — 메타 Rig 실제 실행 추적의 cpppj 대조 (EL-9-19 Rig·spring 부분) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). 개발 실행 · 영어 · 실제 창 · 같은 PC · 고정 시각 25ms(elecpj `?fixed=25`, cpppj `--fixed-frame-ms 25`).

## 왜 실행 추적인가

EL-9-19의 남은 몫은 "Rig 결선 쪽 float 경계"였다. 독립 탐침(E2586~E2589·E2591~E2613)은 같은 입력에서 CPP와 바이트가 같음을 봤지만, 실제 Client가 넘기는 현재 시각·special·카메라 높이·CS 전역이 그대로 이어지는지는 실제 실행에서만 볼 수 있다. cpppj에는 Rig 필드를 남기는 관측이 없어(기존 `session-dump`는 Kernel·Pool만) CP1558로 시험 전용 `test-meta-rig-trace`를 더했다([사용법](exe/cpp-meta-rig-trace-1558-20261224.md)).

## 도구

`elecpj/tools/smoke-meta-rig-trace.mjs`(새 파일):

1. elecpj를 고정 시각으로 띄우고 페이지 안 펌프가 한 프레임씩 진행하며 매 프레임 살아 있는 Rig(필드 0x70=카메라, 0x90=섬)를 cpppj와 같은 행 형식으로 기록한다.
2. elecpj: Multiplayer → 이름 → 로컬 검색 → 내장 서버 → 메타(33).
3. cpppj: 같은 고정 시각, 90프레임에 추적 시작, 100프레임에 `test-local-server-search local` → 발견 → 메타(33).
4. dotnetpj Release(실제 시계, 2.412 시험 입력)가 제3 참가자로 들어온다.

실행 `extracted/e3003-rig-1`(Git 제외): 통과, elecpj 1,858행·cpp 562행, cpp State `42,41,3,4,6,19,34,35,36,26,27,28,29,33`, DN 종료 0.

## 결과

| 대상 | 방법 | 결과 |
| --- | --- | --- |
| 자기 진입 CameraRig(−12→0) | cpp 실측 280행의 시각 열을 elecpj `NativeCameraRig`에 넣어 재생 | 280/280행 필드 전체(토큰 4~11 제외) 비트 일치, 카메라 높이도 일치 |
| 같은 대상, 실측끼리 | cpp 행 ↔ elecpj 행 | 256/280 일치. 24행(184행부터 4행 간격)은 spring이 `now − 저장 시각 ≥ 1/30`로 하위 단계를 나누는데 두 앱의 절대 게임 시각(cpp 11.85초, elecpj 5.7초 기점)이 달라 경계 판정이 한 프레임씩 엇갈린 것. 최종값은 같다 |
| 섬 Rig spring | 직전 행의 spring 바이트(+0x10..0x6c)에서 그 행 시각·직전 프레임 카메라 높이로 elecpj `NativeSpring3d` 한 프레임 진행 | cpp 자기 섬 281/281, elecpj 자기 섬 280/280·DN 섬 279/279·cpp 섬 890/891 비트 일치. 남은 1단계는 프레임 505에 cpp가 끝나 메타를 떠나며 걸린 하강 목표(z −12, kill 1) 사건 |
| 실행 순서 | 같은 재생에서 카메라 높이를 같은 프레임 값으로 바꾸면 208단계 불일치 | 섬 Rig(pid1)가 카메라 Rig(pid2)보다 먼저 돌아 직전 프레임 높이를 읽는 순서까지 같다 |
| 좌표 교차 | cpp 자기 섬 완료 뒤 객체 +0xe/+0x12, cpp Rig 목표 0x1c/0x20, elecpj가 본 cpp 섬 목표 | 세 값 모두 `3b418f42 76824242`(71.6274, 48.6274) |
| spring 밖 필드(0x6c~0x8f) | 양쪽 자기 섬 같은 순번 | 0x7c 한 DWORD만 다름(cpp 5, elecpj 3): CS `CopyImage` 사본의 할당 핸들 번호로 앱별 할당 순서이며 float 경계가 아니다. 지연·kill·가시성 비트·Image 크기는 같다 |

cpp 고정 시각은 화면 표시에 묶이지 않아 20,000프레임을 몇 초 만에 끝내 DN 합류 전에 종료했다(종료 0). 그래서 DN 섬은 elecpj 쪽만 남았고, cpp의 "다른 참가자" 섬 Rig 대조는 elecpj가 본 cpp 섬(위 890/891)과 같은 재생 방법으로 대신했다.

## 고정 시험

- `elecpj/tests/fixtures/meta-rig-trace-cpp-20261224.tsv.gz`(+`.json`: 원본 195,766바이트 SHA-256 `2cf3d130…`, gz `3164dd97…`, cpp 실행 파일 SHA-256 `8c2886c7…`).
- `elecpj/tests/meta-rig-trace-cpp.test.mjs` 3/3(Node26·Node22): fixture 해시, CameraRig 280행 재생, 섬 spring 281단계와 완료 좌표=목표 비트.
- 관련 `port-map`·`native-camera-rig`·`native-island-rig`·`native-spring-3d` 포함 14/14, lint 통과, Electron 대응표 원천 일치.

## 판정

- Electron 대응표 `NativeCameraRig`·`NativeIslandRig`·`NativeSpring3d` 세 행을 partial → port(port 138·partial 40).
- EL-9-19는 Rig·spring 부분을 마쳤다. 남은 몫은 26h 배치 전역(`NativeMetaGeometry`)과 투영 카메라 전역(`NativeMetaProjection`)의 실제 실행 값 대조다(이번 추적에는 그 전역이 행에 들어 있지 않다). 같은 도구에 두 전역을 덧붙여 이어 갈 수 있다.
