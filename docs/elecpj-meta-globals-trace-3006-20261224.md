# E3006 — 메타 26h 배치·투영 전역과 제3 참가자 섬 Rig의 cpppj 실측 대조 (EL-9-19 완료) (2026-12-24)

작업 PC HJOW-Athlon(실행 확인 예외 호스트). 개발 실행 · 영어 · 실제 창 · 같은 PC · 고정 시각 25ms. [E3003](elecpj-meta-rig-trace-3003-20261224.md)의 이어짐.

## 바꾼 것

- cpppj `test-meta-rig-trace`(CP1559 보강): 값이 바뀐 프레임에만 `meta` 행을 덧붙인다 — `geometryMode`, `ChallengeGeometry`(initialized·두 반경·폭/높이·중심 x/y·링 9점·격자 40점), `MetaProjectionState`(sin·cos·카메라 높이·CameraRig 개수·보정·기준 높이/배율). float은 비트 16진.
- `elecpj/tools/smoke-meta-rig-trace.mjs`: 같은 `meta` 행, cpp 프레임 수 `TRACE_CPP_FRAMES`(기본 200,000 — cpp 고정 시각은 매우 빨라 DN 합류 전에 끝나지 않게 함, 끝에 도구가 정리).
- fixture를 이번 실측으로 바꿨다(`meta-rig-trace-cpp-20261224.tsv.gz` 32,456바이트, 원본 650,190바이트 SHA-256 `406823c9…`, cpp 실행 파일 `4e0060a9…`, elecpj 전역 행 본문 SHA-256 `24801fb7…`).

## 실행(`extracted/e3006-rig-2`, Git 제외)

통과. elecpj 1,448행·cpp 1,335행, cpp State `…36,26,27,28,29,33`, DN 종료 0, cpp는 끝에 도구가 정리(SIGTERM).

## 결과

| 대상 | 결과 |
| --- | --- |
| 26h 배치·투영 전역 | 상태 전이 **213개가 양쪽 순서·값(비트) 모두 같다.** 처음 mode0·미초기화·기준 높이 22(0x41b00000)·배율 1 → 메타 진입 뒤 mode1·초기화1·반경 0x420a8276/0x41d504eb·폭 159·높이 133·중심 0x429f413b/0x4285413b·보정1·기준 높이 60(0x42700000)·배율 0x3e85bc84, 진입 카메라 하강 동안 높이 값 전이까지 |
| 제3 참가자(DN) 섬 Rig | cpp·elecpj가 각자 만든 "다른 참가자" Rig의 첫 필드·최종 목표(`3b419f42 76824a42`)가 같다. 정렬한 280프레임의 가시성 비트(0x74)가 모두 같다. 직전 행 재생: cpp 558단계(진입 하강 279 + DN 이탈 하강 279)·elecpj 279단계 비트 일치 |
| 자기 진입 CameraRig·자기 섬 | E3003과 같음: 카메라 280행 재생 일치, 자기 섬 spring cpp 281·elecpj 280단계 일치 |
| spring 밖 꼬리(0x6c~) | 0x7c 한 DWORD만 다름(DN 섬 cpp 8·elecpj 9, 자기 섬 5·3): CS Image 사본 할당 핸들 번호 |

## 고정 시험

`elecpj/tests/meta-rig-trace-cpp.test.mjs` 4/4(Node26·Node22): fixture 해시, 카메라 280행 재생, 섬 spring(자기 281·DN 558)과 완료 좌표=목표, cpp 전역 전이 213개 해시 = 같은 실행의 elecpj 전이 해시·최종 보정값. lint 통과. Electron 대응표 원천 일치(port 140·partial 38), `port-map`·`host-plan` 통과.

## 판정

- Electron 대응표 `NativeMetaGeometry`·`NativeMetaProjection`을 partial → port.
- **EL-9-19 완료**: 원근 좌표·보정·배치 전역과 Rig 결선 float 경계를 실제 실행의 cpp 좌표/float 비트·현재 CS 전역과 대조했다. 남은 실측 차이는 두 앱의 절대 게임 시각 기점(spring 하위 단계 경계)과 Image 할당 핸들뿐이며, 둘 다 구현 차이가 아니다.
