# nsupscale 사용법 — 향상 에셋 업스케일 도구 (dotnetpj, 17차)

`dotnetpj/tools/nsupscale/`의 명령행 도구다. 게임 콘텐츠가 아니며 게임 실행 파일·배포 ZIP에 들어가지 않는다
(`package-dotnetpj.ps1`은 `Netstorm.Game`만 게시한다). 묶음 형식은 [설계](enhanced-assets-design-20261222.md) 3절이다.

## 빌드

```powershell
dotnet build dotnetpj/tools/nsupscale -c Release
```

## 명령

| 명령 | 뜻 |
| --- | --- |
| `pack --data <게임 데이터> --out <빈 폴더> [--scale 1\|2]` | 묶음을 만든다. 배율 1은 원본을 그대로 옮기는 형식 검사용이다 |
| `verify --data <게임 데이터> --pack <묶음 폴더>` | manifest의 원천·출력 SHA-256과 내용을 검사한다. 종료 코드 0 통과, 1 실패 |
| `list --data <게임 데이터>` | 셰이프마다 `adopted`가 고르는 방식(AI·MMPX)을 보여 준다 |
| `sheet --data <게임 데이터> --out <PNG>` | 방식 비교 시트와 작은 그림을 3배 키운 `<이름>-zoom.png`를 만든다(채택 결정용, AI 인자를 주면 AI 열 추가) |

배율 2의 방식은 범주별로 고른다. 생략하면 `mmpx`다.

| 인자 | 가능한 값 |
| --- | --- |
| `--shapes` | `nearest`, `epx`, `mmpx`, `realesrgan-x4plus`, `adopted`(결정된 방식: 유닛·건물·효과는 AI, 지형·정보창 초상·화면 부품은 `mmpx`) |
| `--gifs` | `nearest`, `epx`, `mmpx`, `realesrgan-x4plus` |
| `--cursors` | `nearest`, `epx`, `mmpx` |
| `--ai-tool`, `--ai-models` | AI 방식에 필요한 `realesrgan-ncnn-vulkan.exe`와 `models` 폴더 |

```powershell
dotnet run --project dotnetpj/tools/nsupscale -c Release -- pack --data assets/game-data --out extracted/dn-uptool/pack-2x --scale 2
```

```powershell
dotnet run --project dotnetpj/tools/nsupscale -c Release -- verify --data assets/game-data --pack extracted/dn-uptool/pack-2x
```

저장소의 묶음 `assets/enhanced/pack-2x`를 만든 명령과 출처는 [자산 기록](../assets/enhanced/README.md)에 있다.

## 방식

- `nearest`: 색 번호를 2×2로 복제한다(지금 화면과 같은 모습).
- `epx`: EPX/Scale2x 규칙.
- `mmpx`: MMPX(McGuire·Gagiu 2021). 저자 참고 구현(MIT)을 옮겼고 고지는 `Upscalers.cs`에 있다.
- `realesrgan-x4plus`: 4배 결과를 2×2 평균으로 줄인다. 셰이프는 모양을 MMPX에서 가져오고 색은 원본 둘레의 색 번호로
  되돌려 소유자 색 치환이 그대로 동작한다. GPU에 따라 결과 비트가 다를 수 있어 manifest에 도구·모델 SHA-256을 남긴다.

`nearest`·`epx`·`mmpx`는 같은 입력에서 항상 같은 바이트를 만든다. 색 번호 방식은 원본에 없는 색 번호를 만들지 않는다.

## AI 도구

AI 실행 파일과 모델은 저장소에 없다. HJOW-Athlon에는 `extracted/title-upscale-1442/realesrgan/`(Git 제외)에 있다.
다른 PC에서 새로 내려받는 것은 사용자 확인 뒤에 한다. 확인한 SHA-256은 설계 문서 6절에 있다.

## 검사

```powershell
dotnet test dotnetpj/tests/Netstorm.Upscale.Tests -c Release
```
