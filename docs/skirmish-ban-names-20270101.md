# 스커미시 금지 유닛의 틀린 이름 넷(cpppj 1613 · dotnetpj 2.525 · webpj·elecpj E3095, 2027-01-01)

CM-SKIRMISH-NAMES. 스커미시에서 금지 유닛을 고르는 목록의 이름 넷이 다른 유닛의 이름이었다. 12차에서 표를 만들 때 이름을 추정으로 적은 탓이다. 네 판본이 같은 표를 옮겨 써서 모두 같았다.

| 내부 이름 | 전에 나온 이름 | 게임 자료의 이름 | 한국어 |
| --- | --- | --- | --- |
| `sunWalker` | Fire Ant | Golem | 골렘 |
| `sunBalloon` | Whirligig | Balloon | 벌룬 |
| `windBalloon` | Dust Devil | Air Ship | 에어 쉽 |
| `rainBalloon` | Man o'War | Cloud Floater | 클라우드 플로터 |

- 금지되는 유닛은 전에도 맞았다. 저장된 설정은 내부 이름을 쓰므로 그대로다.
- 화면 번역은 영어 이름을 열쇠로 찾으므로 여섯 언어의 이름도 함께 바로잡혔다.
- 나머지 스물셋은 맞았다. 스물일곱 개의 이름이 TYPE 자료의 `description`과 같은지 보는 시험을 세 곳에 넣었다: `cpppj/tests/SkirmishSetupTests.cpp`, `dotnetpj/tests/Netstorm.Client.Tests/SkirmishSetupTests.cs`, `webpj/tests/skirmish-setup.test.mjs`.
- 전체 회귀: cpppj 5,661건, dotnetpj 11,851건, 실패 0.
