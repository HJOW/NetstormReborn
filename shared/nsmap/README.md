# `nsmap` 공통 표본

커스텀 맵 새 포맷(22차)의 형식 정의와 시험 자료다. cpppj·dotnetpj·elecpj의 시험이 같은 파일을 읽는다. 규칙은 [공통 계약](../../docs/nsmap-contract-20261231.md)이 기준이다.

| 자리 | 내용 |
| --- | --- |
| `nsmap.schema.json` | 구조를 적은 JSON Schema |
| `valid/이름.nsmap` | 열려야 하는 파일. `issues.nsmap`은 열리지만 저장 검사에 걸린다 |
| `valid/이름.expected.json` | 여섯 언어로 푼 대본(`scripts`)과 저장 검사 결과(`issues`) |
| `valid/이름.saved.nsmap.txt` | 다시 저장했을 때의 바이트. 세 판본이 똑같이 써야 한다 |
| `invalid/*.nsmap`, `cases.json` | 거부해야 하는 파일과 오류 코드 |
| `convert/폴더/` | 기존 파일(`map.fort`, `map.<언어>`)과 변환 결과(`expected.nsmap`), 합치지 못한 구역(`expected.issues.json`) |
| `originals.json` | `assets/game-data/d`의 원본 맵을 변환한 파일의 SHA-256 앞 16자리. 세 판본의 변환 결과가 바이트까지 같은지 본다 |

- `issues` 한 줄은 `[error 또는 warning, 코드, 언어, ID 또는 구역]`이고 글자 순서로 정렬한다.
- `expected.issues.json` 한 줄은 `[언어, 구역, 몇 번째, 이유]`다. 이유는 `settings`(설정이 다름), `layout`(메시지 구성이 다름), `missing`(그 언어에 없음), `extra`(그 언어에만 있음)다.
- 이 폴더는 `.gitattributes`에서 줄바꿈을 바꾸지 않게 했다. 바이트를 비교하기 때문이다.

검사와 기대 결과 갱신:

```powershell
python tools/nsmap_check.py samples
```

규칙을 바꿨을 때만 `--write`를 붙여 기대 결과를 다시 만들고, 바뀐 내용을 확인한 뒤 커밋한다. `originals.json`은 `python tools/nsmap_check.py originals --write`로 만든다.
