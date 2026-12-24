# 고해상도 메뉴 타이틀

`titleMenu-1278.png`는 원본 `d/titleMenu.gif`(639×480)를 무료 로컬 Real-ESRGAN으로 처리한 **1278×960 RGB 마스터**다. 게임에는 같은 RGB 픽셀의 `../game-data/d/titleMenu2x.bmp`를 동봉한다. 기존 GIF와 원본 폴더는 변경하지 않는다. AI 모델이나 추론 프로그램은 게임에 포함하지 않으며 실행 중 추론·외부 접속·유료 API는 없다.

2026-12-02, HJOW-Athlon의 AMD Radeon Vega 8에서 공식 portable **20220424 / realesrgan-x4plus** 일반 이미지 모델로4배 처리한 뒤 FFmpeg Lanczos로2배 크기에 맞췄다. 8비트 팔레트로 다시 줄인 비교본은 색 띠가 심해 채택하지 않았다. 원본의 로고 철자·배치·번개·섬 구도를 보존하는 것이 목표이며, 소실된 원화의 정확한 디테일을 복원했다는 뜻은 아니다.

재현 명령(저장소 루트, 출력 폴더는 미리 생성):

```powershell
ffmpeg -i originals/d/titleMenu.gif -frames:v 1 extracted/title-upscale-1442/input.png
extracted/title-upscale-1442/realesrgan/realesrgan-ncnn-vulkan.exe -i extracted/title-upscale-1442/input.png -o extracted/title-upscale-1442/title-x4.png -m extracted/title-upscale-1442/realesrgan/models -n realesrgan-x4plus -s 4 -t 128 -j 1:1:1
ffmpeg -i extracted/title-upscale-1442/title-x4.png -vf scale=1278:960:flags=lanczos -frames:v 1 assets/enhanced/titleMenu-1278.png
ffmpeg -i assets/enhanced/titleMenu-1278.png -pix_fmt bgr24 -frames:v 1 assets/game-data/d/titleMenu2x.bmp
```

도구/모델 출처: [공식 portable 릴리스](https://github.com/xinntao/Real-ESRGAN/releases/tag/v0.2.5.0), [Real-ESRGAN](https://github.com/xinntao/Real-ESRGAN), [ncnn Vulkan 구현](https://github.com/xinntao/Real-ESRGAN-ncnn-vulkan). GPU/도구 버전 차이로 재추론 결과가 비트 단위로 달라질 수 있다. 채택한 자산의 SHA-256은 아래와 같다.

| 대상 | SHA-256 |
| --- | --- |
| 원본 GIF | `94abb526de09f8e9a91f951e978e0b4762dfedd546673b4de0ede0e12971ca12` |
| RGB PNG | `7f660b066ae74f4562f484ebe093e71e4b225cd5afa092c89557fd5bb25d17c9` |
| 배포 BMP | `875174c6e4aa1c0f1e9101b6d833bafe8a24018773928a7de2f0d2604c8092dd` |
| portable ZIP | `abc02804e17982a3be33675e4d471e91ea374e65b70167abc09e31acb412802d` |
| x4plus 모델 BIN | `713ee713b0353afaa27976f0563a64a5043bd70b9bd8936c2e26e25ebcdbcddf` |

게임의 화면 높이 맞춤·가로 중앙·화면 밖 잘림·메뉴 버튼의 입력 위치는 기존 계약을 유지한다. 원본 GIF의 색 번호로 그리는 논리 화면은 보존하고, 최종 색 합성에서 타이틀 RGB와 그 뒤에 실제로 그린 UI의 가림 마스크를 사용한다. BMP가 없는 이전 데이터 폴더에서는 GIF가 계속 표시된다.

## 향상된 에셋 묶음 pack-2x (18차, 2026-12-25)

`pack-2x/`는 옵션 「향상된 에셋 사용」이 쓰는 두 배 크기 그림이다. dotnetpj와 elecpj가 같은 파일을 쓰고, webpj에는 넣지 않는다. 원본 그림은 `assets/game-data`에 그대로 있다.

| 파일 | 내용 | 방식 |
| --- | --- | --- |
| `shapes.nsep` (13.9 MB) | `_shapes.shp`의 유닛·건물·지형·효과·화면 부품 | 유닛·건물·효과는 Real-ESRGAN `realesrgan-x4plus`, 지형·정보창 초상·화면 부품은 MMPX(셰이프별 분류는 `nsupscale list`) |
| `cursors.nsep` | 커서 18개 | MMPX |
| `gif/*.png` (34개, 43 MB) | 타이틀·안내 그림·구름·승리 그림 | Real-ESRGAN `realesrgan-x4plus` |
| `manifest.json` | 원천·출력 파일의 SHA-256, 방식, 도구·모델 SHA-256 | |

전체 57 MB다. 형식은 [설계 3절](../../docs/enhanced-assets-design-20261222.md), 도구 사용법은 [nsupscale](../../docs/dotnet-upscale-usage.md)이다. 배포 고지는 `NOTICE.txt`이며 게임과 함께 배포한다.

HJOW-Athlon에서 위와 같은 도구·모델(20220424, `realesrgan-x4plus`)로 만들었다. 게임은 색 번호 0을 검정, 255를 흰색으로 고정하므로 GIF도 그 색으로 변환했다. 셰이프는 0·255번 색을 쓰지 않는다. 만든 명령:

```powershell
nsupscale pack --data assets/game-data --out <빈 폴더> --scale 2 --shapes adopted --gifs realesrgan-x4plus --cursors mmpx --ai-tool <realesrgan-ncnn-vulkan.exe> --ai-models <models>
nsupscale verify --data assets/game-data --pack assets/enhanced/pack-2x
```

GPU에 따라 AI 결과의 바이트가 조금 다를 수 있으므로 다시 만들면 `manifest.json`도 함께 바꾼다.
