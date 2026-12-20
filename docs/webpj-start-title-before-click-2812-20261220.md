# webpj·elecpj 시작 title 그림을 "클릭하여 시작"보다 먼저 표시 (E2812, 2026-12-20)

## 요구

사용자 요청(webpj·elecpj): "클릭하여 시작"을 누른 뒤에 나오던 시작 그림 세 장(Activision·Titanic Entertainment·Ticonderoga Entertainment)을 "클릭하여 시작" 화면보다 먼저 보인다.

## 바뀐 흐름

| | 순서 |
| --- | --- |
| 이전(E1184) | 로딩 → 클릭하여 시작 → 시작 그림 → 메인 메뉴 |
| 지금 | 로딩 → 시작 그림 → 클릭하여 시작 → 메인 메뉴 |

- 시작 그림 중의 클릭·키는 **남은 그림만 건너뛴다.** 그 입력은 "클릭하여 시작"을 누른 것으로 치지 않는다. 오디오 활성화는 이전처럼 "클릭하여 시작"의 입력에서 한다(그림에는 소리가 없다).
- 로딩의 고정 최소 대기·글꼴·음악 대기(E1300·E1306)는 그림 앞에 그대로 있다. 메뉴까지의 총 대기 시간은 같고 순서만 다르다.
- 원본 State 39 설치 정리(E1280)는 그림 앞에서 한 번 실행한다(원래 순서 유지).
- 설정 적용 뒤 메뉴로 바로 복귀하는 경로는 그림을 보이지 않는다(이전과 같음).
- elecpj의 Native State42 제목(`netstorm-native-title.js`)은 호스트 `title.complete`가 먼저 가져가므로 그대로 메뉴 설치 흐름으로 돌아간다.

## 구현

`webpj/www/netstorm.js`의 `_load`·`_activate`·`_finishTitleScreens`. 번들과 `elecpj/HOST_BOUNDARIES.json`(netstorm.js 해시 한 줄)을 갱신했다.

## 검사 갱신

고정 시각 모드(`?fixed=`)는 프레임이 저절로 흐르지 않아 "클릭하여 시작" 전에 그림 구간을 직접 진행해야 한다. 공용 도우미 `webpj/e2e/start-screens.js`(`passTitleScreens`)를 두고 `title=1`을 쓰는 브라우저 시험·도구가 페이지를 연 직후 부른다. 프레임 수(360)와 게임 시각(9.1초)은 그대로다. `title-screens.spec.js`는 새 순서로 다시 썼고, 언어 적재 단위 시험 2건(`external-access`·`korean`)은 그림을 끄고 새 순서 단언을 더했다.

## 검증 (HJOW-Athlon)

- 실제 Electron 전체화면(`?title=1`, 격리 사용자 폴더): 상태 `loading → title → clickToStart → mainMenu`, 오류0, 화면 확인.
- webpj 연관 단위 558/558, elecpj 연관 단위 184/184.
- 브라우저: `title-screens`·`start-gate`·`long-press-mobile`·`fixed-time`(cpppj 화면·덤프 대조 포함) 16/16.
- 시작 경로를 지나는 나머지 브라우저 시험(L3 포함): 통과77·건너뜀34(전체 미션 시작은 `NETSTORM_L3_ALL=1` 선택 실행 등)·실패1.
  - 실패: `high-dpi` DPR 2의 마지막 `normal-bundle-dpr-no-notice` 화면 비교(차이1,307,799픽셀, 제목 그림을 끈 운영 번들). `netstorm.js`·번들만 변경 전(HEAD)으로 되돌려도 같은 값으로 실패하는 기존 실패다. 이어서 원인을 확인했다: 제품이 아니라 시험 결함이다. 기대 그림을 만드는 표시기를 시험이 소스 모듈에서 따로 `import` 해, 번들 앱이 등록한 고해상도 타이틀 RGB 계층이 빠진다(번들 없는 `debug.html` 은 차이0, 앱의 `_presenter.constructor` 로 만들면 번들 페이지도 차이0). 이 시험 결함은 [E2813](webpj-high-dpi-title-layer-2813-20261220.md)에서 고쳤다.
- webpj `lint`·`build`(6,165,879바이트)·`port-map`, elecpj `lint`·`build`·`port-map`·`boundaries` 통과.
- 정기 전체 회귀는 이번 차례가 아니다.
