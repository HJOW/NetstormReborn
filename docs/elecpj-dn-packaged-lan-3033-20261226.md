# E3033 — dotnetpj와 elecpj 배포본끼리의 LAN 전투와 종료 시간 (2026-12-26)

작업 PC HJOW-Athlon. dotnetpj 2.478과 elecpj E3031의 Windows x64 배포 ZIP을 각각 풀어, 한 PC에서 창 하나씩 띄우고 같은 LAN 전투에 넣었다. 게임 소스와 도구는 바꾸지 않았다. 도구는 `elecpj/tools/smoke-lan-cross.mjs`이며 `NETSTORM_LAN_EXECUTABLE`과 `NETSTORM_CROSS_DN_EXE`로 두 배포본을 지정했다.

| 주최 | 한 일 | 결과 | elecpj 종료 시간 |
| --- | --- | --- | --- |
| elecpj | elecpj가 건물을 지음 | 통과 | 229ms |
| elecpj | dotnetpj가 건물을 짓고 elecpj 화면의 세계에도 완공됨 | 통과 | 234ms |
| elecpj | 주최자를 강제로 끊음 → dotnetpj가 이어받음 → elecpj가 저장한 전투로 돌아옴 | 통과 | 182ms |
| elecpj | 같은 모드를 켜고 시작. 두 게임의 첫 난수 세 개가 같고 각자 자기 사제를 선택함 | 통과 | 263ms |
| dotnetpj | 전투 시작과 두 게임의 정상 종료 | 통과 | 247ms |
| dotnetpj | 주최자를 강제로 끊음 → elecpj가 이어받음 → dotnetpj가 돌아옴 | 통과 | 316ms |
| dotnetpj | 같은 모드를 켜고 시작(위와 같은 확인) | 통과 | 429ms |

일곱 번 모두 두 게임의 마지막 종료 코드가 0이고 elecpj 화면 오류가 없었다. LAN 전투 뒤의 종료도 0.5초 안이라 EL-5-01의 지연은 나타나지 않았다([배포본 24회](elecpj-exit-delay-packaged-3032-20261226.md)).

보지 않은 것: 도구의 dotnetpj 건설 선택지(`CROSS_DN_BUILD`)가 elecpj 주최만 지원해 dotnetpj 주최의 건설은 보지 않았다. 전투의 승패와 PC 두 대의 통신도 이번 범위가 아니다.
