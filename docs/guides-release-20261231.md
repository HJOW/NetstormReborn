# 사용자 맵 폴더의 `Guide` 파일 지원 배포본(2026-12-31, CM-GUIDE-1)

작업 PC HJOW-Athlon. cpppj [1606](cpp-canon-1606-20261231.md)과 dotnetpj [2.520](dotnet-guides-2520-20261231.md)의 배포본이다. elecpj는 전부터 이 폴더를 읽어 바꾸지 않았다([E3085](nsmap-release-20261231.md) 배포본 그대로).

## 배포본(`dist/`)

| 파일 | 크기 | SHA-256 앞 16자리 | 실행 확인 |
| --- | ---: | --- | --- |
| `netstorm-cpppj-1606-win-x64.zip` | 258,979,445 | `dcea6634bd31b99e` | 예 |
| `netstorm-dotnetpj-2.520-win-x64.zip` | 267,403,318 | `e43c98b421bf54dc` | 예 |
| `netstorm-dotnetpj-2.520-linux-x64.tar.gz` | 260,436,624 | `8292ccd3b8b230c9` | 예(WSL) |

cpppj ZIP의 `Netstorm.exe`는 `44f9e6802a3552eeb25e378c1bd5405602e1d3666779e4791cda0810a9d8918a`, `R.exe`는 `2fe2ea905baf4a0ffbf9f24093969238cae47c8141e0157bb2d7bd83f5fe81cf`이다.

## 압축 해제본에서 확인한 것

| 경우 | cpppj | dotnetpj Windows | dotnetpj Linux |
| --- | --- | --- | --- |
| 편집·저장·Test Battle·중복·손상·사용자 캠페인·번역 알림(`edit`·`files`·`campaign`·`merge`) | 29/29 | 29/29 | 29/29 |
| `CustomMaps\D`의 캠페인(`guide`) | 8/8 | 8/8 | 8/8 |

`guide`는 문서의 예제를 `CustomMaps\D`에 두고 목록·안내·미션 시작을 확인한다. 같은 이름의 파일이 게임에 든 캠페인을 대신하는지와, 파일 40개를 더해 107개가 된 목록도 본다.

## cpppj 전체 회귀

커밋 `feaf46191`의 시험 프로그램으로 **5,642/5,642 통과, 실패 0**(417초). 1603의 5,638건에 새 시험 4건을 더한 수다. 1604·1605의 편집 화면 수정도 이 실행에 들어 있다. `NETSTORM_USER_DATA`를 격리했고 사용자 저장 폴더의 파일은 실행 전후 SHA-256이 같다.

## 확인하지 않은 것

- dotnetpj 전체 회귀. 최신은 2.519의 11,823건이고 이번에는 관련 시험 56건만 돌렸다.
- 맵 교차 열기와 Win32 실제 입력은 1605·2.519 배포본에서 본 것이다. 이번 수정은 캠페인 목록만 바꿨다.
- 사람이 하는 맵 완주와 번역 문장 검수.
