# E2961 메타 장면 한국어 표시와 번역 누락 보완 (EL-9-83, 2026-12-23)

`elecpj/tools/smoke-meta-two.mjs`에 표시 언어 선택(`NETSTORM_META_TEST_LANGUAGE`, 기본 1 영어)을 더하고, 메뉴 단추를 현재 언어의 번역 라벨로 찾게 했다. 한국어(2)로 실제 Electron 두 창 메타 장면(입장·항해·전투 좌석 참가·설명 입력·채팅·정렬/제외/옵션 메뉴·이탈)을 끝까지 돌렸다(종료0·콘솔 오류0).

```powershell
$env:NETSTORM_META_TEST_LANGUAGE='2'; node elecpj/tools/smoke-meta-two.mjs extracted/<새 폴더>; Remove-Item Env:NETSTORM_META_TEST_LANGUAGE
```

## 관측

한국어로 나온 것: `구역 1의 플레이어`, `새 전투 설명`, `현재 전투에서 떠날까요?`·예/아니오, 전투 옵션 중 `다리 슬롯`·`유닛 생산 속도: 빠름`·`제네레이터 범위`·`처치 보상`, 제외 유닛 목록의 썬·윈드·레인·썬더.

영어로 남은 것은 두 종류였다.

1. **원본이 번역 함수로 찾는데 표에 키가 없던 것(누락, 보완함).** cpppj 메타 코드의 `translate("…")` 호출을 전부 뽑아 한국어 표와 대조했다: `Battle Options\n`, `Click To Add`, `Exclude which unit:\n`, `Sort Game Options By\n`, 참가자 이름 서식 `~j%s%s~w%s\n~yLevel ~w%d ~yRank ~w%d\n`, 그리고 원본 번역 플래그가 켜진 전투 옵션의 값 `Very Long`·이름 `Alliances Breakable `(끝 공백 포함)·제외 메뉴 제목 `Spells`. 8개 키를 공통 표 `assets/lang/korean/xlat.korean`(cpppj·dotnetpj)과 웹 표 `webpj/translations/xlat.korean`(webpj·elecpj, `prepare-assets`로 `www/data` 사본·매니페스트 갱신)에 같은 값으로 넣었다. 다시 돌린 화면에서 `눌러서 추가`·`제외할 유닛:`이 한국어로 나온다. [화면](elecpj-meta-korean-2961.png)
2. **원본이 번역하지 않는 것(원본 동작, 그대로 둠).** 원본 전투 옵션 표(cpppj `RawBattleOptionText.cpp`)의 번역 플래그가 꺼진 옵션 이름·값(`Game Type`/`Netstorm Standard`, `Map Size`/`Small`…, `Map Density`, `Spells`, `Alliances`, `Allow Sending Money`, `Money per Geyser` 등), NSInfo 패널의 고정 문구(`Main Server`, `Game Type`, `Game Options`, `(Sort By)`, `Excluded:`, 정렬 방식 칸의 `Click To Add`), 정렬 메뉴의 두 행(`Show Only Changed Options`·`Show All Options`, 원본도 번역 호출 없이 작성). 이것들을 한국어로 바꾸려면 원본 동작을 바꾸는 것이라 네 판본 공통 결정이 필요하다(사용자 결정 대기로 기록).

## 확인

| 확인 | 결과 |
| --- | --- |
| 한국어 메타 두 창(`extracted/e2961-meta-ko2`·`-ko3`) | 20단계 통과, 종료0·오류0 |
| 웹 번역표 해석기로 새 8개 키 조회 | 모두 번역문 반환 |
| `prepare-assets --check` | exit0 |
| 웹 한국어 관련 시험 7파일 | 217/217 |
| elecpj `editor-korean`·DN Assets 한국어 시험(GameResources·KoreanMissionBody) | 3/3·15/15 |

cpppj `KoreanTextTests`는 돌리지 않았다(공통 표에 키를 더하기만 했다).

## 남은 것

- 다른 다섯 언어(일·독·불·서) 표에도 같은 누락 키가 있는지 확인과 보충(UV-3 문장 검수와 함께).
- 원본이 번역하지 않는 메타 문구를 11.01에서 번역할지 결정(위 2번).
