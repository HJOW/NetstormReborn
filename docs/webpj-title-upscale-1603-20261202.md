# WB04-E1603 메뉴 타이틀 RGB 업스케일과 시작 화면 검사 (2026-12-02)

## 결과

CP1442/1443의 1278×960 RGB 자산을 webpj와 elecpj 공용 메뉴에 적용했다. 원본639×480의 정확한2배이며 무료 로컬 Real-ESRGAN으로 생성했다. 제작 명령·도구/모델 출처·SHA-256은 [자산 문서](../assets/enhanced/README.md)에 있다. `titleMenu2x.bmp`는 공통 자산과 웹 복사본이 동일한3,682,614바이트이며 원본 GIF는 유지한다.

웹 클릭 시작 화면과 메인 메뉴가 같은 고해상도 배경을 쓴다. 화면 높이 맞춤·가로 중앙·좁은 화면비의 양옆 자르기는 E1541 그대로다. 실제 인덱스 표면별 RGB/가림 계층을 추가하고, 불투명 UI가 같은 팔레트 인덱스를 다시 쓰더라도 타이틀을 덮게 했다. 투명 글자 바깥·부분 갱신·팝업 닫기·월드 화면 전환을 구별한다. 원본 팔레트/게임 인덱스·논리 시계·입력은 유지하며 BMP가 없는 구자료 묶음은 GIF로 대체한다.

`prepare-assets`로 공개 자료510파일, 웹 운영 번들5,914,184바이트, Electron 운영 번들6,106,569바이트를 생성했다. Electron 전용 코드는 웹에 넣지 않았다. 게임 전체 해상도 업스케일(EL-6)은 이 정적 메뉴 자산 작업과 별도다. 기존 배포 ZIP은 새로 만들지 않았다.

## 검증

| 항목 | 결과 |
| --- | --- |
| 웹 신규/연관 단위 | 63/63 통과(신규 RGB6 포함) |
| 자료·운영 번들 신선도 | 10/10 통과, 실제 재빌드와 커밋 번들 동일 |
| 웹 lint/build | 성공 |
| Electron lint/build/host build | 성공 |
| Electron 전체 | 337/337 통과·실패/미실행0(348.420초) |
| Electron 경계/대응표 | 57파일·직접 throw29곳/15파일, 대응210행·원천 일치 |
| 웹 대응표 | 1,160행·오류0·추가 판정 필요0, 고정 기준선 유지 |
| 실제 웹 | Chromium 1280×720·800·960·1024, 클릭 시작→타이틀 클릭→메뉴→Options→ESC 복귀 모두 성공 |
| 실제 Electron | 1024×768 동일 흐름 성공, 수정한 기존 `smoke-electron.mjs` 전체도 종료0 |
| 보호 파일 | originals/CD/기존CPP fixture/AGENTS 2,815파일 SHA-256 불변 |

신규 단위 검사의 첫 실패는 검사 자산 목록에 필수 커서 경로가 빠진 원인이었고 검사 준비를 교정했다. 처음 UI 진단의 Options 버튼 검색도 실제 command target인 소문자 `options`로 고쳤다. 제품이나 기존 fixture를 기대값에 맞춰 바꾸지 않았다.

최종 `tools/testing/menu-title-check.cjs`는 `title=1`을 강제하고 시작 상태 세 단계를 기록한다. Canvas 색과 적재 자산 대조 외에 PNG를 Pillow로 읽어 별도 마스터 PNG와 독립 대조했다. UI와 겹치지 않는 상단150행: 웹143,850·159,750·191,700·192,000픽셀, Electron153,300픽셀 모두 차이0. 화면 전체 고유색은10만색 이상이며 실제 로고·버튼·섬 그림을 육안 확인했다. 자료는 `extracted/menu-title-ui/{web-report,electron-report}.json`과 같은 폴더 화면, 추가 로그는 `extracted/title-upscale-1442/`다. 과거 웹 전체 E1600 Node26/22 각7,122통과를 이번 전체 재실행으로 세지 않는다. 다음 정기 E1604 Node26·E1608 Node26/22는 유지한다.

## 별도 요청: 스플래시에서 멈춘 UI 검사

기존 `elecpj/tools/smoke-electron.mjs`는 `title=1`로 열고 클릭 시작만 누른 뒤 타이틀에서 메뉴를 기다렸다. 타이틀을 넘기는 클릭이 빠져 있었다. 공용 `tools/testing/enter-main-menu.mjs`가 현재 상태를 읽어 `clickToStart`와 `title`을 각각 클릭하고 실제 `mainMenu` 상태를 확인하도록 교정했다. 메뉴 버튼을 실수로 누르지 않도록 Canvas 좌상단을 클릭하고, 총 제한시간과 실패 시 현재 상태/클릭 이력을 남긴다. 캡처나 클릭 뒤 자동 전환된 경우에는 현재 상태를 다시 확인한다.

최종 웹4회·Electron1회 모두 `clickToStart:click → title:click → mainMenu:ready`를 명시적으로 관측했다. 기존 Electron 셸 검사도 같은 helper로 실행해 종료0을 확인했다. `smoke-color-cache.mjs`의 타이틀360프레임 검사는 의도적으로 프레임을 진행시키는 독립 오라클이므로 그대로 둔다. CPP/DN 고정 시계의 별도 문제와 외부 클릭 방식은 [DN1.440](dotnet-canon-1440-20261202.md)에 있다. 공통 재실행 방법은 [UI 검사 안내](testing/menu-title-ui-guide.md)를 따른다.

## cpppj 변경 판정과 인계

- CP1443 `ClientMain`·`GumpDraw`·`RawBackgroundGifControls`·`Renderer`·`Screen` 다섯 대응행은② 재반영, base `329d2ac69`. 새 `MenuTitleColor.h/.cpp`는 기존 기준선 밖이므로 별도 목록48파일 중 이번2파일로 기록한다. 웹 구현은 `www/render/menu-title-color.js`, Electron은 같은 구현을 공유한다.
- CP1438/1439 `UberGump`의 Edit 이관 계측/로딩창은 웹① 제외·Electron③ EL-EDLOAD-0~2 후속으로 판정해 base `d46d19343`를 기록했다. 제외행 `EditorMapCatalogFiles`·`SoloMapCatalog`의 계측/목록도 같은 EL 후속이다. 이 작업으로 Edit 로딩창을 완료 처리하지 않는다.
- 일반 WEB/EL goal의 사용자 일시 중지는 유지한다. 이번 별도 타이틀 요청 E1603만 완료했으며 다음 새 단위는 E1604, 기존 재개 순서는 EL-EDLOAD-0~2 → EL-8b4b2b2b다. 다른 TYPE·섬·Test Battle·LAN 등은 이번 범위 밖이다. 사용자 직접 플레이/물리 환경 확인은 실행하지 않았다.
