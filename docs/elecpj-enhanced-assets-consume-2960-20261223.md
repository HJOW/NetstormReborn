# E2960 EL-14-01 — 향상된 에셋 공용 묶음 소비 설계·분리 경계 (2026-12-23)

18차 향상된 에셋은 dotnetpj가 만든 공용 묶음(DN-UPTOOL-1 [형식 명세 3절](enhanced-assets-design-20261222.md), DN 2.382)을 elecpj가 그대로 소비한다. webpj에는 들어가지 않는다(AGENTS). 이 단위는 소비 구조를 정하고, 명세만으로 구현할 수 있는 읽기·검증 부품을 만들었다. 묶음 자체(DN-ENH-1)는 아직 없으므로 표시·옵션·배포는 EL-14-02~04에서 한다.

## 결정

| 항목 | 결정 |
| --- | --- |
| 저장소 위치 | DN과 같은 `assets/enhanced/pack-2x/`(공용, 원천). elecpj 저장소에 사본을 두지 않는다 |
| 패키지 위치 | 각 OS 패키지의 `resources/app/enhanced/pack-2x/`(EL-14-04에서 패키지 스크립트가 복사). **`webpj/www/data`·`webpj/www/dist`에는 넣지 않는다** — webpj 공개 자산 511파일·`prepare-assets`·번들이 바뀌지 않는다 |
| 검증(메인) | `elecpj/main/enhanced-pack-verify.js`의 `verifyEnhancedPack(packDir, gameDataRoot)`. manifest `formatVersion` 1·배율 2~8, 원천 SHA-256이 현재 게임 데이터와 같고 모든 출력 파일의 SHA-256·크기가 manifest와 같을 때만 사용. 아니면 `usable:false`와 사유(`absent`·`sourceMismatch:…`·`outputMismatch:…` 등)를 돌려 원본 자산으로 돌아간다. 묶음 밖·절대·역슬래시 경로는 거부. 앱 시작 때 한 번 돌려 결과를 오류 로그(7차 구조)에 남기는 것은 EL-14-03에서 결선 |
| 해독(렌더러) | `elecpj/src/platform/enhanced-pack.js`의 `parseEnhancedShapePack`·`decodeEnhancedShape`. Node API 없음. 반환 모양을 webpj `ShapeDatabase.decode`와 같게(`{ width, height, left, top, indices, opacity }`) 해 표시 합성층이 원본 그림 자리에 바로 쓰게 했다. 묶음에 없는 프레임은 `null`(원본 사용) |
| 전달 | 렌더러에는 경로·Node 객체를 주지 않는다. 검증을 통과한 경우에만 기존 앱 전용 주소(`netstorm-app://game/`)에 `enhanced/` 접두를 허용해 파일 바이트를 받는다(EL-14-02에서 `resolveRequestFile` 허용 목록에 추가). 실패하면 접두를 열지 않는다 |
| 확장 지점 | 공유 `webpj/www`를 바꾸지 않는다. EL-6(FSR 1.0·안티앨리어싱)과 같은 방식으로 Electron 표시기(`upscale-controller.js`·`adaptive-output.js`) 쪽에 N배 표시 층을 붙인다. 게임 판정·입력은 계속 논리 8비트 화면 기준이다(계획 2절). 셰이프 단위 교체가 공유 렌더러 안쪽을 지나야 하면 그때 webpj 동작이 바뀌지 않는 호스트 확장(`app.platform.extensions`) 하나만 더한다 — 확장이 없으면 기존 분기 그대로 |
| 옵션 키 | DN과 같은 `options.cfg` `enhancedAssets`(0/1), 기본값은 사용자 결정 D-ENH-2(권장 0). EL-14-03 |

## 확인

| 확인 | 결과 |
| --- | --- |
| `elecpj/tests/enhanced-pack.test.mjs`(명세 바이트 배치로 합성한 묶음) | 4/4 — 헤더·항목·행 토큰 RLE 해독, 매직·버전·배율·잘린 표·범위 밖 payload·중복·행 폭 초과 거부, 원천/출력 SHA 일치·불일치·없음·형식 버전, 묶음 밖 경로 5종 거부 |
| elecpj lint·`port-map`(228행 원천 일치)·`boundaries` | 통과(새 파일은 원본 대응이 없는 11.01 기능) |
| webpj `elecpj-separation`·`bundle-fresh` | 통과. webpj 소스·번들·자산 변경 없음 |

## 남은 것

- 형식 명세가 "초안"이다. DN-ENH-1 묶음이 나오며 형식이 바뀌면 두 부품을 같이 고친다.
- EL-14-02(표시 합성층)·03(옵션·저장)·04(배포)는 DN-ENH-1 묶음과 사용자 결정 D-ENH-1·2 뒤.
