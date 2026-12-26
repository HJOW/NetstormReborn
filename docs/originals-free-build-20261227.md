# 원본 폴더 없이 빌드·배포하기 — CP1584 · DN 2.480 · EL E3036 (2026-12-27)

작업 PC HJOW-Athlon. `originals`·`originalCD`가 2026-12-26 Git에서 빠져, 새로 받은 저장소에서는 일부 빌드·배포 스크립트가 원본을 찾다가 멈췄다. 필요한 자료를 저장소에 담고 읽는 곳을 바꿨다. 작업은 12-26에 시작했으나 [블루스크린](testing/windows-bsod-options-disk-20261227.md)으로 두 번 끊겨 12-27에 마쳤다.

사용자 결정(2026-12-26): "정해주실 것 (인트로) 영어판과 독일어판은 기존 그대로, 그외 언어는 영어판으로. elecpj 편집 맵 자료는 필요한 파일만 저장소에 담아줘. 원본 편집 맵과 서버 목록 파일을 저장소의 assets/original-maps/d 폴더에 복사해 넣어줘"

## 원본 대신 읽는 자리

| 자료 | 저장소 위치 | 쓰는 곳 |
| --- | --- | --- |
| 인트로 영상 2개 | `cpppj/assets/MOVIE` | cpppj·dotnetpj·elecpj(webpj는 영상이 없다) |
| 원본 지도 432개·본문·`!rootservers.dat`, 모두 1,017개 | `assets/original-maps/d`(원본 바이트 그대로) | elecpj 개발 실행의 Edit·배포판·소스 배포판, 원본 폴더가 없을 때의 cpppj 배포판 |
| 그 밖의 게임 데이터 | `assets/game-data` | dotnetpj·webpj·elecpj, 원본 폴더가 없을 때의 cpppj 배포판 |
| 원본 커서 18개 | `cpppj/src/app/cursors/*.cur` | cpppj 실행 파일의 리소스 |

- elecpj는 `assets/original-maps`를 먼저 읽고, 없을 때만 `originals`를 본다. 개발 실행이 원본 폴더에 쓰지 못하게 막는 목록에는 `originals`를 더했다.
- cpppj 배포 스크립트는 `originals`가 있으면 전처럼 그것을 쓴다. 없으면 저장소 자료를 쓰고, 원본 `Netstorm.exe`는 넣지 않는다.
- cpppj는 원본 `Netstorm.exe`가 없으면 아이콘·로딩 그림·커서를 자기 리소스에서 읽는다. 커서 18개는 원본 실행 파일의 것과 바이트가 같다. 그 전에는 원본이 없으면 커서가 Windows 기본 화살표로 바뀌었다.

## 원본 영상이 없는 언어의 인트로(D14)

설정의 영상 이름이 `<언어>intro2x.smk`이고 그 파일이 없으면 같은 폴더의 `englishintro2x.smk`를 쓴다. 영어·독일어와 다른 이름의 사용자 영상은 바꾸지 않는다. 메인 메뉴의 Intro 단추도 같은 규칙이라 여섯 언어 모두에 나온다. cpppj `ResolveIntroMovie`, dotnetpj `RawIntroMenu.ResolveIntroMovie`, elecpj `resolveMovie`가 같은 규칙이다.

## 확인

| 대상 | 결과 |
| --- | --- |
| cpppj 전체 검사 | 최종 실행 파일로 5,569건 실패 0(344초). Release 빌드 경고·오류 없음 |
| cpppj 배포 ZIP 두 개 | 원본 폴더로 만든 것 2,138항목, 저장소 자료로 만든 것 2,114항목. `tools/verify_cpp_package.py`가 둘 다 통과했다. 차이는 원본 EXE·`!color.dat`(색 캐시)·맵 제작자의 메모와 음악 등 24개뿐이고, 공통 파일은 `BUILD_INFO.txt`만 다르다 |
| 저장소 자료 ZIP의 실행 | 한국어 첫 실행에서 영어 영상 재생 → 메인 메뉴(Intro 단추 표시), 종료 0 |
| dotnetpj | 인트로·메뉴·영상 집중 시험 207건 통과(12-26), 최종 상태의 인트로·영상 35건 통과(12-27). 한국어 첫 실행의 영상과 메뉴를 실제 창에서 확인했다 |
| elecpj | 원본 폴더 없는 복사본에서 빌드, 소스 ZIP(지도 1,017개), 배포 ZIP(지도 1,016개와 서버 목록)을 만들었다. 배포본의 Edit 열기·재열기·종료와 개발 실행의 한국어 Edit가 종료 0. 집중 시험 48건, lint, 대응표, 경계 검사 통과 |
| 소스 배포판 검사 | 106개 단언 통과 |
| 새 체크아웃 | 커밋한 상태를 새 폴더에 꺼내(원본 폴더 없음) 네 판본을 처음부터 빌드하고 cpppj·dotnetpj·elecpj 배포 ZIP과 elecpj 소스 ZIP을 만들었다. 모두 종료 0. cpppj 스크립트가 원천을 저장소 자료로 스스로 바꿨고 `verify_cpp_package.py`를 통과했다. 세 배포 ZIP에 영상 두 개, elecpj ZIP에 지도 1,016개가 들어 있다 |

배포본 Edit 창 검사는 12-26 첫 실행에서 렌더러가 죽어("Target crashed") 실패했고, 두 번째 실행은 블루스크린으로 끊겼다. 12-27에 같은 배포본으로 다시 돌려 모든 단계를 통과했다. 첫 실패의 원인은 찾지 못했다.

## 새 체크아웃에서 찾아 고친 것

webpj의 `npm run check-assets`가 새 체크아웃에서만 실패했다. 공통 일본어 번역표 `assets/lang/japanese/xlat.japanese`는 CRLF와 LF가 섞여 있는데 줄바꿈 보존 규칙이 없어, Git이 새로 꺼낼 때 `webpj/www/data`의 사본과 바이트가 달라졌다. `.gitattributes`로 고정하고 본문을 다시 담았다. 글은 바뀌지 않았다. `core.autocrlf`를 켠 상태와 끈 상태 모두에서 통과한다.

<a id="original-tests"></a>

## 원본 폴더 없이 시험하기(D15 ②)

사용자 결정(2026-12-27): "정해주실 것 추천 방법대로 해줘". 제안은 경로를 저장소 사본으로 바꾸고, 원본 실행 파일이나 `netstorm.tarc`가 필요한 시험은 원본이 없으면 건너뛰는 것이었다. `netstorm.tarc`는 저장소의 것이 원본과 바이트가 같아, 건너뛰지 않고 저장소 것으로 돌린다. 원본 `Netstorm.exe`와 CD판(`originalCD`)이 필요한 시험만 건너뛴다.

| 판본 | 읽는 자리 | 원본 폴더 없는 결과 |
| --- | --- | --- |
| cpppj | `cpppj/tests/OriginalInputs.h`의 `PatchRoot`·`CdRoot`·`RequireOriginal`. 시험 파일 102개의 경로를 바꿨다 | 전체 5,569건 실패 0, 27건 건너뜀(CD판 26건, 원본 EXE 1건) |
| dotnetpj | `dotnetpj/tests/Shared/OriginalInputs.cs`. 시험 파일 16개 | 고치기 전 실패 59건(Core 15·Client 44). 고친 뒤 전체 11,696건 실패 0, CD판 9건, 원본과 재빌드 `R.exe` 대조 1건, 전부터 따로 켜야 도는 소리 장치 시험 2건 건너뜀 |
| webpj | `assets/game-data`. 시험 파일 5개 | 고치기 전 실패 5건. 고친 뒤 전체 7,577건 실패 0, 3건 건너뜀(CD판 1건 포함) |
| elecpj | `elecpj/tests/original-input.mjs`, `assets/original-maps`, `assets/game-data`. 시험·보조 파일 32개 | 전체 4,137건 실패 0, 원본 EXE 대조 1건 건너뜀. 따로 도는 30분짜리 재생 묶음 9건 통과 |

- 원본이 있는 작업 폴더: cpppj 전체 5,569건 실패 0·건너뜀 0(349초). dotnetpj 바뀐 시험 203건, webpj 56건, elecpj 715건과 lint 모두 통과.
- **`assets/game-data`는 원본과 완전히 같지 않다.** 단가를 조정한 `d/sunArcher.type`·`d/sunBlocker.type`, `d/options.cfg`, `d/titleMenu2x.bmp`가 더해져 있고 `TEST02`는 옛 판이며 본문의 줄바꿈이 다르다. cpppj 시험은 이 파일들을 빼고 `assets/original-maps`를 덮은 사본을 `cpppj/build/test-data/original-1078`에 만들어 읽는다. 그 1,332개 파일이 모두 원본과 바이트가 같은 것을 대조했다.
- cpppj에서 CD판 때문에 건너뛰는 시험 중 두 판본을 도는 것은 10.78 쪽을 먼저 모두 검사한 뒤 멈춘다. 건너뛴 시험은 `[SKIP]` 줄과 `N skipped` 줄로 따로 나온다.
- **줄바꿈.** elecpj 관측 자료 36개는 LF 기준으로 해시가 적혀 있는데 새 체크아웃에서 CRLF로 풀려 200건 넘게 실패했다. `.gitattributes`에 LF로 고정했다. `cpp-title-callers-e2203`의 두 파일은 반대로 저장소 본문만 LF로 바뀌어 있어, 기록된 해시와 같은 CRLF 본문으로 다시 등록했다. elecpj 관측 기록 7개는 보조 파일의 경로 변경에 맞춰 원천 해시만 갱신하고 이전 해시를 함께 적었다. 관측값은 바꾸지 않았다.
- **함께 고친 시험.** `ModLanBattle_RealTcpDeferredHostSeedArrivesBeforeNative1`이 PC가 바쁠 때 드물게 실패했다. TCP 접속이 끝나기 전에 상태를 확인했기 때문이다(16개씩 동시에 돌려 3,321회 중 19회 재현). 접속을 확인한 뒤 검사하도록 바꾸고 같은 부하로 1,920회 돌려 실패 0을 확인했다. 제품 코드는 바꾸지 않았다.

## 하지 않은 것

- 제품 변경(CP1584·DN 2.480·E3036)을 커밋할 때는 세 판본의 전체 회귀를 돌리지 않았다. 같은 날 뒤이은 원본 없는 시험에서 전체를 돌려 모두 통과했다. webpj 제품 소스는 바꾸지 않았다.
- cpppj의 원본 없는 최종 전체 실행은 위 LAN 시험을 고치기 직전 프로그램으로 했다. Acronis 서비스가 실행 파일을 잡고 있어 그 폴더에서 다시 링크하지 못했다. 고친 LAN 시험은 원본이 있는 작업 폴더의 전체 실행과 반복 실행으로 확인했다.
- 새 체크아웃에서 만든 ZIP을 풀어 실행하지는 않았다. 실행 확인은 위 표의 앞선 ZIP으로 했다.
- 리눅스·맥에서는 실행하지 않았다.
