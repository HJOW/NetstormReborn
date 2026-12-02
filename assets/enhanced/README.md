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
