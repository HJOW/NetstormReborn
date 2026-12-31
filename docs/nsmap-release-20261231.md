# 22차 `nsmap` 배포본과 맵 제작 안내(2026-12-31, CP-NSMAP-7·DN-NSMAP-5·EL-NSMAP-5)

작업 PC HJOW-Athlon. 세 판본의 배포본을 만들고 압축을 푼 상태에서 확인했다. 제품 코드는 바꾸지 않았다. elecpj 단위 번호는 E3085다.

## 배포본(`dist/`)

| 파일 | 크기 | SHA-256 앞 16자리 | 실행 확인 |
| --- | ---: | --- | --- |
| `netstorm-cpppj-1605-win-x64.zip` | 258,968,859 | `fd9bf1a46546d260` | 예 |
| `netstorm-dotnetpj-2.519-win-x64.zip` | 267,401,324 | `088ab49a5158643c` | 예 |
| `netstorm-dotnetpj-2.519-linux-x64.tar.gz` | 260,377,563 | `258a21bea84c191c` | 예(WSL) |
| `netstorm-elecpj-win-x64-e3085.zip` | 427,056,663 | `cb475e168850f332` | 예 |
| `netstorm-elecpj-linux-x64-e3085.zip` | 392,560,422 | `eddebdd39982fdcb` | 예(WSL) |
| `netstorm-elecpj-win-arm64-e3085.zip` | 424,692,068 | `a0312299f7aecdcb` | 장치 없음 |
| `netstorm-elecpj-linux-arm64-e3085.zip` | 393,651,931 | `6b8516f0f3896a85` | 장치 없음 |

cpppj ZIP의 `Netstorm.exe`는 `b7d30bceed735539f620f6e31cf58acf110d9ed99f738193e733f81f43b506f2`, `R.exe`는 `f16e1fd72a3aadc3877ef74cd9aaaea6ca74c77af1652a71c9d2cab989822e37`이다. macOS용은 macOS에서만 만들 수 있다. webpj는 `nsmap` 대상이 아니라 만들지 않았다.

## 안내 문서

- [nsmap.md](formats/nsmap.md)(새 문서): 파일 위치, 게임에서 만드는 순서, 기존 맵, 사용자 제작 캠페인, 직접 고치기, 오류 코드.
- [mission-script.md](formats/mission-script.md)·[fort.md](formats/fort.md)·[형식 목록](formats/README.md)에서 새 문서로 연결했다.
- [게임 도움말](../helps/index.html)의 플레이 안내에 "나만의 맵 만들기"를 한국어·영어·일본어로 더했다.

## 압축 해제본에서 확인한 것

| 확인 | cpppj | dotnetpj | elecpj |
| --- | --- | --- | --- |
| Windows: 편집·저장·Test Battle·다른 이름·중복·손상·새 버전·사용자 캠페인·번역 알림(네 경우) | 29/29 | 29/29 | 29/29 |
| Linux x64: 같은 네 경우 | 해당 없음 | 29/29 | 29/29 |
| 문서의 사용자 제작 캠페인 예제 | 통과 | 통과(Windows·Linux) | 통과(Windows·Linux) |
| 세 배포본이 저장한 맵 4개를 열어 다시 저장 | 같음 | 같음(Windows·Linux) | 같음(Windows·Linux) |
| Win32 키보드·마우스 입력으로 새 맵 → 메시지 편집 → 저장 → 테스트 전투 | 통과 | 통과 | 확인 도구가 원래 화면 좌표 클릭과 키 입력을 쓴다 |

- 한국어 편집 화면 9개의 글자와 저장 결과는 cpppj와 dotnetpj 배포본이 같다(12/12).
- Linux에서 맵 폴더 이름이 `D`이든 `d`이든 두 판본이 맵을 찾는다.
- 소스 배포판: dotnetpj와 elecpj 모두 다른 폴더에 풀어 빌드했다(오류 0). dotnetpj는 그 실행 파일로 6가지를 확인했고, elecpj는 빌드까지만 보았다.

명령:

```powershell
python tools/mcp_cpp_nsmap_smoke.py --output extracted/<새 폴더> --exe <푼 폴더>/Netstorm.exe --game <푼 폴더>/game
python tools/mcp_dn_nsmap_smoke.py --output extracted/<새 폴더> --exe <푼 폴더>/Netstorm.exe
$env:NETSTORM_TEST_PACKAGE='<푼 폴더>'; node elecpj/tools/smoke-nsmap.mjs <새 결과 폴더>
```

문서 예제는 `--case guide`(elecpj는 결과 폴더 뒤에 `guide`)로 따로 본다. cpppj와 dotnetpj는 게임 폴더에 파일을 넣으므로 `extracted` 아래에 푼 배포본에서만 실행된다.

## 찾은 것

- **`Guide` 파일을 두는 폴더가 판본마다 다르다.** cpppj는 `game\d`, dotnetpj는 `game-data\d`에서만 캠페인 목록을 읽는다. elecpj는 맵과 같은 `CustomMaps\D`에서도 읽는다. 전부터 있던 차이이고 문서에는 지금 동작대로 적었다. 설치 폴더에 쓸 수 없으면 cpppj와 dotnetpj에서는 캠페인을 더할 수 없다. [CM-GUIDE-1](../LEFT_JOBS.md#cm-guide-1)로 등록했고, cpppj 1606과 dotnetpj 2.520에서 고쳤다([배포 기록](guides-release-20261231.md)).
- 이 PC의 `python3`는 Microsoft Store로 연결되는 빈 실행 파일이라 `elecpj/tools/package-linux.sh`가 압축 단계에서 멈춘다. 실제 Python을 부르는 `python3` 래퍼를 `PATH` 앞에 두고 만들었다.

## 확인하지 않은 것

- **cpppj 전체 회귀.** 마지막은 1603의 5,638건이다. 1604·1605의 편집 화면 수정은 관련 시험(17건·15건)과 실제 창으로만 확인했다. dotnetpj 2.519와 elecpj E3084의 전체 회귀는 통과했다. **그 뒤 1606에서 5,642건을 돌려 실패 0이었다**([기록](guides-release-20261231.md)).
- ARM64 실행, macOS, 사람이 하는 맵 완주와 번역 문장 검수.
