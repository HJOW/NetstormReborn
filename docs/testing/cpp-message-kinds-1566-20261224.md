# CP1566 유효 메시지12~15 복원

10.78 메시지 생성자004d0600의18칸 분기표에서 남아 있던12~15를 연결했다. 피격/Spell 획득은 원래 문구·마지막 공백·10초 기한·Idle을 유지한다. Cheated는 경고음 이후 현재 Player 색과 번역 이후 현재 이름을 사용하며 기한0·Idle 없음이다. CD10.72는 기존1~11 범위를 유지한다.

| 종류 | 보호 PE 문구/분기 | 수명 |
| --- | --- | --- |
| 12 | 004d2bde / 00516098 `~E~rYour island is under attack!` | 10초 |
| 13 | 004d2be5 / 00516074 `~E~rYour units are under attack!` | 10초 |
| 14 | 004d2bec / 00516058 `~E~rA Spell was collected ` (끝 공백 포함) | 10초 |
| 15 | 004d074a / 004d2d24, 색 `brwumylo`와 현재 이름의 Cheated | 영구 |

집중 선택 검사 **80/80·실패0·종료0**, 보호 원본·기존 fixture·AGENTS 불변을 확인했다. 새 검사는 일반/Challenge 이름 주소·8색·효과 사이 owner/이름 변경·무효 owner·장치 누락·실제 Board/StyleText/렌더링/정리를 확인한다. 기존 원문 fixture를 변경하지 않았다. 실제 전투에서 자연 피격을 새로 재현한 검사는 아니다.

현재/마지막 디컴파일 PC는 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 정적 PE 명령/문구 기록과 원시 검사 로그는 `extracted/evidence/cpppj/message-kinds-1566/`에 보존한다. [검사 결과](cpp-message-kinds-1566-20261224-results.json). 다음1567에서 현행 기본 전체 회귀,1568에서 최종 배포와3차 감사를 진행한다.
