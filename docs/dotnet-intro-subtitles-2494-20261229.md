# DN 2.494 — 영어 인트로의 네 언어 번역 자막 (2026-12-29)

작업 PC HJOW-Athlon(Windows 10). [DN-SUB](../LEFT_JOBS.dotnetpj.md#dn-sub)의 단위 기록이다. 자막 자료는 elecpj와 같은 [공통 파일](../assets/intro-subtitles.json)이고, 자료를 만든 과정은 [E3045](elecpj-intro-subtitles-20261228.md)에 있다.

## 1. 동작

- 한국어·일본어·프랑스어·스페인어에서 자기 언어의 인트로 영상이 없어 `englishintro2x.smk`를 대신 재생할 때만 자막이 나온다. 영어·독일어와 사용자가 넣은 해당 언어 영상에는 나오지 않는다.
- 자막 줄은 지금 화면에 올린 영상 프레임 번호로 고른다. 소리를 꺼도, 건너뛰거나 다시 재생해도 기준이 같다.
- 영상 바로 아래 검은 여백에 가운데 정렬로 최대 두 줄을 그린다. 매 프레임 여백까지 다시 그리므로 이전 글자가 남지 않는다.
- 자막 파일이 없거나 깨졌으면 기록만 남기고 영상은 그대로 재생한다.

| 코드 | 하는 일 |
| --- | --- |
| `IntroSubtitles.cs` | 자료 읽기, 언어 판정, 프레임별 줄 찾기, 여백 안의 줄 배치 |
| `HostMovieControls.cs`·`ClientHostGame.Movies.cs`·`ClientHostGame.Intro.cs` | 첫 실행과 메뉴 Intro의 재생 화면에 자막을 함께 그림 |
| `BitmapFont.cs`·`WindowsBitmapFont.cs` | 자막 글꼴(24픽셀, 일반 굵기). 한국어는 갈무리11, 일본어는 Noto Sans JP |
| `ClientHostGame.Mcp.cs` | 재생 중 상태에 영상 이름·프레임·소리 시각·자막 줄 수를 더함(확인용) |
| `Netstorm.Game.csproj`·`source-package.list`·`package-dotnetpj.ps1` | `assets/intro-subtitles.json`을 `lang/intro-subtitles.json`으로 넣고 배포 필수 항목으로 검사 |

cpppj에는 이 기능이 없어 `PORT_MAP.tsv`에는 새 행을 넣지 않았다.

## 2. 확인 중에 고친 것

한국어 Windows에서 프랑스어 "maîtrise"가 "maî trise"처럼 벌어졌다. Windows의 `GetCharABCWidthsA`가 한국어 시스템에서 0x80 이상 글자에 모두 같은 폭을 돌려주기 때문이다. 자막 글꼴은 유니코드 글자로 폭을 다시 읽는다.

메뉴의 일반 글꼴도 같은 함수로 폭을 읽는다. 그쪽은 cpppj와 화면을 맞춰 둔 값이라 바꾸지 않았다.

## 3. 확인

빌드는 개발 빌드(Release), 입력은 자동화(MCP), 시계는 실제 시계다. 도구: `dotnetpj/tools/exp_intro_subtitles.py`.

| 확인 | 결과 |
| --- | --- |
| 여섯 언어 × 640×480·1280×720, 첫 실행과 메뉴에서 다시 재생 | 자막 전 0줄, 첫 대사 1줄, 두 번째 대사 2줄, 대사 사이 0줄. 영어·독일어는 항상 0줄 |
| 화면의 글자 위치 | 가운데 정렬이고 영상과 겹치거나 잘리지 않음(640×480은 아래 80픽셀 안) |
| 영상 프레임과 소리 시각의 차이 | 최대 약 65ms(한 프레임 66.7ms 안) |
| Escape로 건너뛰기, 메뉴에서 다시 재생 | 자막이 남지 않고 처음부터 다시 맞음 |
| 한국어 640×480 자연 종료 | 끝까지 약 126초를 1,750번 읽어 줄 수가 자료와 모두 같음. 끝난 뒤 메뉴에 자막이 남지 않고 다시 재생해도 같음 |
| 창 종료 | 모두 종료 코드 0 |
| 단위 시험(자막·글꼴·영상) | 52/52 |

프랑스어·스페인어 640×480과 여섯 언어 1280×720은 위 2의 수정 뒤에, 나머지 640×480 네 언어는 수정 전에 확인했다. 수정은 0x80 이상 서양 글자의 폭만 바꾼다.

## 4. 남은 것

- 배포 ZIP 확인은 21차 캠페인 마무리(DN-KYIS-06)에서 함께 한다.
- 번역 문장의 모국어 검수와 스피커로 듣는 확인은 사용자 몫이다([사용자 개입 목록](../LEFT_JOBS.dotnetpj.md#user-needed)).
