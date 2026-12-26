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

## 하지 않은 것

- dotnetpj·webpj·elecpj의 전체 회귀는 돌리지 않았다. 직전 전체 회귀(DN 2.479, 웹·Electron E3035)는 모두 통과했다. webpj 소스는 바꾸지 않았다.
- 원본 파일을 직접 읽는 시험은 원본이 없으면 여전히 실패하거나 건너뛴다([CM-ORIG-3](../LEFT_JOBS.md#cm-orig-1), 사용자 결정 대기). 새 체크아웃에서 이번 변경의 elecpj 시험 18건 중 4건이 `originals/d/TEST01.fort`를 못 찾아 실패했다. 원본이 있는 폴더에서는 모두 통과한다. dotnetpj 인트로 시험 28건은 새 체크아웃에서도 통과했다.
- 새 체크아웃에서 만든 ZIP을 풀어 실행하지는 않았다. 실행 확인은 위 표의 앞선 ZIP으로 했다.
- 리눅스·맥에서는 실행하지 않았다.
