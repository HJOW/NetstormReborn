# Electron 편집 세션 준비 부모 — WB04-E1531

## 범위와 근거

EL-8b를 선택/신규 자료 부모(b1), 실제 파일·등록·설치 장치(b2), 편집 Session·State1/4·입력 연결(b3), 섬·다리 조작(b4)으로 나눈다. 이 단위는 b1의 순수 부모만 완료한다. 목록 행 선택 뒤 실제 편집 월드 설치는 b2·b3에 남으며 메인 메뉴의 동작을 미리 성공 처리하지 않는다.

| cpppj 원천 | 대조 커밋 | Electron 모듈 |
| --- | --- | --- |
| `client/FortSelection.cpp` | `f4493776a781121067e3a5781d2c9831ed332111` | `src/editor/fort-selection.js` |
| `o/RawNewFort.cpp` | `51e2d8f48ac7949ce094a88748cb9c0689ae3505` | `src/editor/raw-new-fort.js` |

## 보존한 계약

- Fort 선택은 pending 이름과 next 첫 DWORD를 예약한다. AskEditFort의 mode2→현재 lastEditFort→pending→Refresh2→LoadEditable 순서, ReadFort의 현재 문자열 토큰·pending 복귀 뒤 mode 재조회와 next1/6 덮어쓰기를 보존했다. 전투 State14에서만 파일을 다시 읽고 State bit1·시각 DWORD·섬 없는 경우 bit2를 변경한다. 각 callback 뒤 현재 슬롯/owner를 다시 읽으며 next의 나머지35DWORD는 보존한다.
- pending 문자열의 첫NUL 앞 점은 진단한다. 실제 BYTE 뷰 복사는 진단 이후 현재 원본을 전방으로 읽어 겹침과 callback 변경을 보존한다. 물리 범위 오류 이전의 부분 복사를 되돌리지 않는다. 문자열 고리80칸과 입력 큐40칸/원본 인자 파서는 공유 구현을 사용한다.
- NewFort manager는 정확한20BYTE 헤더의 원본 필드만 변경한다. 존재하는 파일의 임시 manager 생성·가상 이름·삭제·소멸·해제 순서와 두 할당 실패의 서로 다른 중단 경계를 보존한다. 현재 manager를 헤더에 공개한 뒤 초기화한다. 하위 생성자는 실제 공유 `constructTemplateDataManager`를 사용해 독립 관측과 비교했다.
- 신규 자료는 Subscriber -1, 번역 Unnamed의 현재 handle 복사, 설정/제목/등록,120BYTE Territory, 현재 SP의 float32 차감, Core 첫10BYTE 초기화, 공유 난수 준비·비영 lowWORD seed, 현재 handle/owner Subscriber 저장, Territory/Money·State 종류 순서를 보존한다. 난수 callback이 바꾼 seed 상위WORD와 현재 owner·handle 포인터를 다시 읽는다.
- 파일 부재 부모는 두 차례 path 조회, State bit0·통지·신규 자료 복귀 뒤 alternate1 공개·Subscriber 재읽기를 수행한다. 기존 파일이면 신규 장치 없이 false다.

새 자료의 번역 장치는 `Uint8Array` BYTE 뷰를 제공한다. 제품 현지화 문자열은 다음 장치 단위에서 UTF-8로 인코딩한다. 이 단위에서 Node API나 실제 파일 경로를 렌더러에 새로 노출하지 않았다.

## 검증

기대 출력은 기존 원본 x86 fixture의 출력 열에서만 읽었다. 장치 재진입은 fixture 입력에 지정된 변경만 공급했다.

| 독립 fixture | 전체 행 | 대조 내용 |
| --- | ---: | --- |
| `fort-selection-x86.tsv` | 3,672 | 두 정밀도·현재 전역·State32BYTE 두 슬롯·부분 next·pending·전체 trace |
| `new-fort-manager-x86.tsv` | 48 | manager276BYTE 두 개·header20BYTE·버전 전역·실패 PC 구분·trace |
| `new-fort-data-x86.tsv` | 1,248 | 현재 handle 두 개·Core16BYTE·State288BYTE·Territory120BYTE·seed·float32 SP·trace |
| `new-fort-missing-x86.tsv` | 26 | alternate·State288BYTE·trace |
| `new-fort-missing-bits-x86.tsv` | 78 | State bit0의 실제 OR·현재 owner·trace |

합계 **5,072행 전부 일치**했다. release·보조 키·미선택 장치·부분 실패·BYTE 겹침·진단 후 원본 변경·큐 마지막 요청 덮어쓰기·기존 파일 분기도 별도로 통과했다.

- Electron 전체97/97, 실패/취소/미실행0,18.975초. `elecpj/out/e1531-electron-tests.log`.
- Node22.23.5 집중6/6, 실패0,1.542초. `elecpj/out/e1531-node22-focused.log`.
- Electron lint 통과. NaN 비트 대조 파일은 `nan-exact.mjs`를 첫 import로 사용한다.
- 두 모듈은 아직 제품 진입 번들의 import 그래프에 들어가지 않는다. 실제 게임 실행이 필요한 연결 검증은 b2·b3 이후에 수행한다. E1530 웹 회귀 대상 소스/번들은 이 준비 중 변경하지 않았다.
