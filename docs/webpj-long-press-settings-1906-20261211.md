# WB04-E1906 — 길게 누르기 설정 저장(WB-LPRC-1a)

## 구현과 근거

공통 계약 `docs/long-press-right-click-20261206.md` 2.4~2.6과 CPP1450~1452의 `LongPressRightClick.cpp`를 대조했다. `SETTING_DEFINITIONS`에 `longPressRightClick`(기본1)과 `longPressRightClickMs`(기본1500)를 추가했다. 시작만으로 저장하지 않으며 기존 localStorage·설정 JSON 복사/불러오기·Reset All 경로를 공유한다. 과거 JSON에 키가 없으면 기본값으로 이행한다.

두 키는 CPP `ParseLongPressConfigInt`와 같이 부호 없는 십진 문자열 전체와 0~2147483647의 정수만 받는다. 켜짐은0만 꺼짐이고 나머지 유효 정수는1이다. 시간은1000·1500·2000·2500·3000만 받는다. 무효 저장값은 기본값으로 읽고 무효 직접 변경·JSON 불러오기는 거부한다. 문자열의 선행0은 cfg와 같이 허용하며 Tell 명령의 선행0 거부는 후속1b에서 별도로 구현한다.

웹/EL 판정은 공통 설정②다. 대응표 밖 `LongPressRightClick.cpp/.h`의 설정 부분만 이번에 소비했다. 상태기계·대상 판정과 물리 입력은 WB-LPRC-2에 남아 있다. `RawGameMenus`·`UberGump`의 행 base는1b 및2의 메뉴·입력 판정 전이므로 유지한다.

## 검증

- Node26 집중: `long-press-settings`·`settings-transfer`·`reset-all` 20/20.
- Node22 새 설정 검사:5/5.
- Electron 연관: `options-file-store`·`port-map` 7/7.
- 양쪽 lint 통과.
- 양쪽 빌드 통과. 웹 번들6,082,742바이트·Electron 번들7,540,686바이트. 최종 웹 번들 일치/웹 분리 검사3/3.
- 웹 대응표1,160행·오류0, Electron 대응표 원천 일치, 공유 경계57파일·직접 throw28곳/15파일로 유지.
- 웹 Node26 정기 첫 실행7,233/7,234·실패1·취소/skip/todo0(822,328.5008ms): `popup.test.mjs`의 설정 기본값 전체 객체와 키 개수32 고정 기대가 새 두 키를 빠뜨려 실패했다. 기존32개와 두 새 기본값을 명시하고 개수를34로 고쳤다. 제품 코드는 유지했다. `popup`·새 설정 집중19/19와 수정 검사 파일 lint 통과. 첫 실행은 정기 통과로 합산하지 않으며 전체 재실행의 최종 결과를 아래에 갱신한다.
- 최종 Node26 정기 전체:7,234/7,234·실패/취소/skip/todo0, 674,305.2367ms, exit0. 로그는 `webpj/extracted/webpj-e1906-node26-full-final.log`(Git 제외)다. 다음 정기는 웹 Node26 E1910, Electron/Node22 E1907이다.

원본/CD와 기존 fixture는 수정하지 않았다. 게임/별도 창은 실행하지 않았다. Options와 실제 포인터 변환은 아직 연결하지 않았다. Electron cfg의 엄격한 문자열 보존과 CPP 양방향 실물 호환은 EL-LPRC-1에서 확인한다.
