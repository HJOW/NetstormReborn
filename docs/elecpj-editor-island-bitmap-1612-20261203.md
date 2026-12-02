# 섬 그림과 같은 Session 연결(E1612)

EL-8b4c1b의 지도·후보 그림 생성을 구현했다. 실제 섬 창과 21개 그림 목록의 공개는 EL-8b4c1c, 실제 섬 추가·이동·삭제는 EL-8b4c2~3에서 이어 간다.

## 근거와 구현

- `EditorIslandBitmap.cpp/.h` 기준 `5883902812483dceaa9507c92b652549f85b1050`: 실제 TYPE의 SHP0을 hotspot과 원문 200×200 stride로 그린다. 투명 255를 빈 bitmap 0과 구별한다.
- `RawCampaignEditorIsland.inc` 기준 `a526af5e42bf5ab7d68099f057139f4800125a2c`: 같은 설치 Session의 Template owner·manager·Territory reader·frames/piece를 사용한다. 대상은 World와 다른 독립 14×14 지도이며 같은 크기의 World 사본으로 실제 월드를 대체하지 않는다.
- 공유 `RawTerrainContext` → `RawTerrainGrowth.RunNormal` → `MarkEdges` → `RawTerrainBitmap` 순서와 owner×4323 로컬 난수를 유지한다. 분류 캐시는 같은 Client의 `terrainBitmaps()`에서 빌려 다음 이미지/Session까지 유지한다.
- 지도는 현재 owner와 저장 Territory20행으로 만들고 후보는 owner0·위치 무시로 만든다. RawImage 변환은 지도 crop0·후보 crop1이다. 창 전용21행의 seed는 저장 Territory20행과 구별하고 비활성 행만 공유 게임 난수로 보충한다.
- 정상 loaded 공개 전·반납 뒤·다른 Session·잘못된 모드·World 자체/비14×14 대상은 거부한다. manager 부재는 null/false이며 대상 지도를 지우지 않는다. 선택된 SHP 실패 앞의 최초 분류 완료도 보존한다.

## 검증

원본 x86 관측의 전체 픽셀을 직접 읽었다. 기존 fixture는 수정하지 않았다.

| 자료 | 행 수 | LF 정규화 SHA-256 |
| --- | ---: | --- |
| `island-bitmap-x86.tsv` | 28 | `fc10eb07e99800cab63682b7f3d287130a2a38a3cdcb71ddcff546f1f6383d23` |
| `island-bitmap-parent-x86.tsv` | 12 | `5e09783b6f7d6eab409852bb8506b9c9839df57d7081b5d1bd66f53a1947ade1` |

두 x87 제어값, offset bounds, owner0/1/8과 실제 14×14 크기를 포함한40행의 전체 픽셀이 일치했다. 실제 SHP bitmap28행은 분류·난수·texture102→97 조회 순서도 일치한다.

집중4/4 통과(`elecpj/out/e1612-island-bitmap.log`, 44.628초). 기존 TEST01·신규 빈 Fort는 실제 checkpoint→UI/tail→State 공통 확정→commit으로 설치했으며 loaded를 임의로 쓰지 않았다. 지도/후보/shape 생성 전후 Pool·청크·섬 목록·게임 난수·저장 파일이 같고, 최초 녹색 조회는 각 Client에서 한 번이었다. manager 부재·대상 오류·반납 뒤 요청·21행의 반복 seed 무소비도 확인했다.

첫 집중 검사에서 시험의 `islands.bytes()` 호출과 반납 뒤 오류 문구 기대값을 고쳤고, Session 연결의 FrameCodeTable→codes 배열과 `owner.assets.game` 조회를 교정했다. 교정 뒤 기존/신규 모두 통과했다.

Electron 전체는361/361 통과, 실패·취소·미실행0(642.779초, `elecpj/out/e1612-tests-full-clean.log`)이다. 최초 전체의354통과/7실패는 빌드의 출력 디렉토리 재생성과 IPC 검사가 겹쳐 `editor-host.cjs`가 일시 부재했던 경합이다. 빌드 완료 뒤 영향받은 두 파일13/13 통과와 전체361/361을 순차로 확인했다. 이후 빌드와 같은 산출물을 읽는 전체 검사는 순차 실행한다.

정기 Node26.13.0 웹 전체는7,135/7,135 통과, 실패·취소·미실행0(2,142.338초, `elecpj/out/e1612-web-tests-full-node26.log`)이다. E1608의7,132건 이후 추가된 E1611의3건도 포함한다. 다음 정기는 E1616 Node26→Node22다.

lint/build 통과, 대응표210행·경계57파일/throw29곳·15파일 일치다. 웹 운영 소스·번들은 변경하지 않았고 웹5,916,017바이트·Electron6,111,006바이트를 유지한다.

## 다음 작업

EL-8b4c1c에서 실제 일곱 자식·21개 후보 목록·수명과 Add Island factory를 접합하고 실제 창을 확인한다. 이번 단위는 실제 제품 창이 열리거나 섬 추가/이동/삭제가 완료됐다는 판정이 아니다. 사용자 허용 범위 밖의 공격·포획·희생·승리 재현은 진행하지 않았다.
