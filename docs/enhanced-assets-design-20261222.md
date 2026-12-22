# DN-UPTOOL-1 — 그래픽 자산 인벤토리와 향상 에셋 묶음 설계 (2.382, 2026-12-22)

[17·18차 계획](enhanced-assets-plan-20261222.md)의 DN-UPTOOL-1 산출물이다. 도구·자산·제품 코드는 아직 만들지 않았다.
수치는 공통 자산 `assets/game-data/`를 2026-12-22에 읽어 센 것이다(집계 방법: SHP 블록·프레임 헤더와 GIF 블록 구조를 직접 해석).

## 1. 인벤토리

| 범주 | 원천 | 수치 | 게임에서의 그리기 경로(DN) | 향상 대상 |
| --- | --- | --- | --- | --- |
| 셰이프 | `d/_shapes.shp` 5,618,120바이트 | 블록 116, 프레임 3,783(그림 3,692 + 특수 91), 서로 다른 레코드 3,241(**그림 내용 기준 3,195**), 픽셀 합 8,284,460(내용 중복 제거 7,241,379), 최대 407×774, 프레임 컬러맵 0 | `SpriteDraw`·`SpritePixelTarget`(일반/색표), `VfxDraw`·`VfxMappedDraw`, `RawTileSprites`(지형 타일), `RawShapeToBuffer`(연소·미리보기 캡처), `CursorPreviewRender`(배치 미리보기), `ClientMetaSpriteDraw`·`MetaImageGump`(메타맵), `MarkupGameAssets`·`ImageGump`(UI 아이콘) | 대상 |
| GIF | `d/*.gif` 34개 | 640×480 30개, 639×480(`titleMenu`), 1024×768(`windflyer`), 512×512 2개(구름), 모두 1프레임, 픽셀 합 10,833,440 | `HostBackgroundGifs`·`BackgroundGifStorage`(배경), `HostStartupScene`(타이틀), 정보창 유닛 그림, `RawRendererClouds`(구름), 승패 화면 | 대상 |
| 팔레트 | `d/*.COL` 32개 | 256색 | `GamePalette`·`PaletteFlash`·`PaletteShade` | 비대상(색표는 그대로 쓴다) |
| 타이틀 RGB | `d/titleMenu2x.bmp`(CP1442, 1278×960) | 1개 | `MenuTitleColor` | 이미 향상본(D-ENH-3) |
| 커서 | `cursors/RT_CURSOR_3~20.bin` | 18개, 32×32 단색, 핫스폿 | `HostOriginalCursor`·`SoftwareCursorOverlay` | 대상 |
| 리소스 그림 | 실행 파일 RT_BITMAP147(로딩 두루마리, `Loading147.bmp` 내장) | 1개 | `ClientHostGame.LoadingScreen` | 대상(작음) |
| 메타 그림·편집 섬 그림 | 요새 자료에서 실행 중에 만든다(`BuildMetaParticipantImage`·`ClientEditorIslandBitmap`) | 파일 없음 | 셰이프를 합성 | 합성 층의 N배 확대 또는 셰이프 향상본으로 재합성 |
| 글꼴 | `.chfnt` 18개, 외부 `fonts/` | — | `BitmapFont`·`EmbeddedBitmapFont` | **비대상**(글자는 글꼴 경로가 따로 있다) |

선·타원·HP 막대·Gump 테두리 같은 절차 그림은 원천 파일이 없으므로 1배 결과를 N배 최근접 확대해 같은 층에 합성한다.
특수 레코드 91개는 그림이 아니므로 묶음에 넣지 않고 원본 SHP에서 그대로 읽는다.

## 2. 범주별 후보 방식 (채택은 D-ENH-1)

| 범주 | 후보 | 비교 대상 | 비고 |
| --- | --- | --- | --- |
| 셰이프(유닛·건물·효과) | (가) 색 번호 보존 확대 — EPX/Scale2x 계열, MMPX 계열 | (다) AI 확대 후 원래 그림의 색 번호 범위로 재양자화, (나) RGB(비교용) | 소유자 색 8비트 범위 치환·그림자·섬광이 그대로 동작해야 하므로 (가)를 우선 후보로 본다 |
| 지형·섬 타일 | (가) | (다) | 타일 이음새 검사 필수(이웃 색을 경계 밖으로 연장해 확대) |
| 정지 그림 GIF(유닛 초상·타이틀·승패) | (나) 로컬 AI RGB | (가) | CP1442 타이틀에서 8비트 재양자화는 색 띠로 기각 |
| 구름 GIF(512×512 반복) | (나) 반복 경계를 덧댄 AI | (가) | 확대 전에 3×3으로 이어 붙여 가운데만 잘라 이음새를 없앤다 |
| 커서(단색 32×32) | (가) | — | 핫스폿 2배 |
| 로딩 두루마리 | (나) | (가) | 1개라 비용이 작다 |

배율은 2배를 기준으로 한다(논리 1280 → 2560). 3840×2160은 2배 층 위에 기존 FSR 1.0으로 1.5배를 더하는 것을 기본 후보로 두고,
4배 마스터는 크기·성능 측정 뒤에만 검토한다.

## 3. 묶음 형식 명세 초안 (DN·elecpj 공용, `formatVersion` 1)

위치는 `assets/enhanced/pack-2x/`다. 배포 ZIP에서는 게임 데이터 옆 `enhanced/pack-2x/`에 둔다.

```
pack-2x/
  manifest.json
  shapes.nsep        색 번호 보존 셰이프(방식 (가)·(다))
  atlas-NNN.png      RGB 셰이프를 채택한 경우의 RGBA 아틀라스(방식 (나), 없어도 된다)
  gif/<원본이름>.png  GIF의 향상 RGB
  cursors.nsep       커서(색 번호: 0 검정, 1 흰색, 투명)
```

### 3.1 manifest.json

```json
{
  "formatVersion": 1,
  "scale": 2,
  "tool": { "name": "nsupscale", "version": "…" },
  "methods": [ { "id": "mmpx", "note": "…" }, { "id": "realesrgan-x4plus", "modelSha256": "…" } ],
  "sources": [ { "path": "d/_shapes.shp", "sha256": "…" }, … ],
  "outputs": [ { "path": "shapes.nsep", "sha256": "…", "bytes": 0 }, … ],
  "gif": [ { "source": "d/victory.gif", "output": "gif/victory.png", "method": "…", "width": 1280, "height": 960 } ],
  "manualFixes": [ "block:frame …" ]
}
```

- 경로는 묶음 폴더 기준 `/` 구분이다. 모든 출력 파일의 SHA-256이 manifest와 같아야 사용한다(하나라도 다르면 원본 자산으로 복구).
- 원천 SHA-256이 현재 게임 데이터와 다르면 묶음 전체를 쓰지 않는다.

### 3.2 shapes.nsep / cursors.nsep (리틀 엔디언)

| 오프셋 | 크기 | 뜻 |
| --- | --- | --- |
| 0 | 4 | 매직 `NSEP` |
| 4 | u32 | formatVersion(1) |
| 8 | u32 | scale(2) |
| 12 | u32 | 항목 수 N |
| 16 | N×24 | 항목: u16 block, u16 frame, u32 payloadOffset(파일 처음 기준), u32 payloadLength, i32 xmin, i32 ymin, u16 width, u16 height |
| 그 뒤 | 가변 | payload: 원본 SHP와 같은 행 토큰 RLE(0=행 끝, 1 n=투명 n, 홀수 t=(t>>1)바이트 복사, 짝수 t=다음 1바이트 (t>>1)번 반복). 헤더 없음 |

- xmin·ymin은 원본 프레임의 xmin·ymin×scale, width·height는 원본 폭·높이×scale이다. 같은 그림을 쓰는 프레임은 같은 payloadOffset을 가리킨다.
- cursors.nsep의 `block`은 0, `frame`은 RT_CURSOR 번호이며 xmin·ymin은 −핫스폿×scale이다.
- 디코더는 DN의 `ShapeDatabase.Decode`와 webpj·elecpj의 SHP 디코더 토큰 처리를 재사용할 수 있다.

### 3.3 RGB 아틀라스(방식 (나)를 셰이프에 채택한 경우만)

`atlas-NNN.png`(최대 4096×4096, RGBA)와 manifest의 `atlas` 배열(항목: block, frame, atlas, x, y, width, height, xmin, ymin)을 쓴다.
소유자 색을 RGB에서 재현하기 위한 범위 마스크가 필요하면 같은 크기의 8비트 `atlas-NNN-index.png`를 더한다. 채택 전에는 만들지 않는다.

## 4. 저장 키와 메뉴

- `options.cfg` 키 `enhancedAssets`(0/1). DN·elecpj가 같은 키를 쓴다. 기본값은 D-ENH-2(권장 0).
- cpppj는 이 키를 쓰지 않는다. cpppj가 설정을 다시 저장할 때 키가 보존되는지는 DN-ENH-4에서 확인한다(`graphicsApi`와 같은 방식).
- 메뉴 문구는 공통 `assets/lang/`에 「향상된 에셋 사용」 6개 언어로 넣는다(DN-ENH-4).

## 5. 크기 추정

| 대상 | 원본 | 2배 추정 |
| --- | --- | --- |
| 셰이프 색 번호(방식 (가)) | 5.6MB(중복 제거 7.3M픽셀) | 약 29.3M픽셀, RLE 15~22MB |
| 셰이프 RGB 아틀라스(방식 (나)) | — | RGBA PNG 30~50MB |
| GIF 34개 RGB | 4.9MB | 43.3M픽셀, PNG 35~55MB(CP1442 타이틀 1.3바이트/픽셀 기준) |
| 커서·로딩 | 수 KB | 100KB 미만 |

합계는 방식 (가)+(나)GIF에서 약 50~80MB다. 저장소에 커밋할지는 D-ENH-4에서 측정값으로 묻는다.

## 6. 도구·모델과 라이선스

| 대상 | 출처 | 라이선스·조건 | 배포 |
| --- | --- | --- | --- |
| EPX/Scale2x 계열 | 공개된 알고리즘 설명(Eric Johnston의 EPX, AdvanceMAME Scale2x 설명) | 설명을 근거로 직접 구현(외부 소스를 옮기지 않는다) | 도구에만 |
| MMPX | McGuire·Gagiu, "MMPX Style-Preserving Pixel Art Magnification"(JCGT 2021) 논문 | 논문 설명을 근거로 직접 구현. 참고 구현을 옮기면 그 라이선스를 구현 단위에서 확인·고지 | 도구에만 |
| Real-ESRGAN `realesrgan-x4plus` | [xinntao/Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN) v0.2.5.0 portable, ncnn Vulkan | 저장소 BSD-3-Clause(구현 단위에서 배포본 고지 파일로 재확인) | **게임·배포 ZIP에 넣지 않음**. HJOW-Athlon의 `extracted/title-upscale-1442/realesrgan/`(Git 제외) 재사용 |

확인한 로컬 도구의 SHA-256: `realesrgan-ncnn-vulkan.exe` `07e49f7c…1a0c`, `realesrgan-x4plus.bin` `713ee713…cddf`(CP1442 기록과 같다).
새 도구·모델 내려받기는 사용자 확인 뒤에 한다.

## 7. 사용자 결정

[계획 6절](enhanced-assets-plan-20261222.md#decisions)의 D-ENH-1~4를 그대로 둔다. 이 설계에서 새로 생긴 결정은 없다.

## 8. 다음 단위

DN-UPTOOL-2(도구 골격·1배 왕복): `dotnetpj/tools/nsupscale/` C# 콘솔 프로젝트가 `Netstorm.Assets`로 셰이프·GIF·커서를 읽어
`scale: 1` 묶음을 만들고 원본 디코딩과 픽셀 동일함을 검사한다. 솔루션에는 넣되 게임 프로젝트가 참조하지 않는다.
