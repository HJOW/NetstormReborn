# CPP1530/1540 Session 소유권 첫 통합 대조(E2887)

제품은 수정하지 않았다. `WB/EL-CP1530-1`은 동일 Template/장기 물리·실제 Session Runtime owner·현재 Host 밖 PID의 수명이라는 범위로 마감했다. CPP1530/1540 전체, 특히 자식 소멸 순서와 부분 생성 실패의 전체 통합은 계속 미완료다.

| 범위 | 실제 결선과 검사 |
| --- | --- |
| 연속 Session | 기존 실제 Netstorm Client 적재 검사를 두 회로 늘렸다. 원시 Fort를 각 회 다시 파싱하고 같은 `_campaignSharedServices()`의 Template·Storage·Pool·Hash·TYPE·Kernel을 빌린다. 매 회 실제 Load와1000개 초과 객체, 세대1→2, dispose 뒤 대여 해제와 같은 Client 장치 보존을 확인한다. |
| Runtime owner | 실제 Session 메타 마커 삭제/반납과 State 자식 증빙 검사 두 곳의 빈 객체 owner를 실제 RawCampaignSession 자체로 교체했다. 실제 발급 pin.owner 동일성과 정상/예외 배송 후 해제, 실제 마커 삭제와 Player/AI/Kernel 증빙·callback 중 반납 거부 단언은 유지한다. |
| 외부 PID | 기존 실제 ProcessHost/Kernel 검사에서 Host 소유 Regular만 정리하고 외부 프로세스는 PID·소멸 횟수0으로 남음을 확인한다. 검사 소유자가 관측자 수명 안에서 명시 Remove하여 정확1회 소멸·빈 Kernel까지 검증한다. 기존 Native Clear 잔류/PID 재사용/현재 전역·낡은 증빙 거부는 보존한다. |
| Native/실제 World 인접 | 기존 Electron 직렬화 owner fixture·전체 Native Client/Session 준비·실제 CampaignGameWorld 검사25건으로 동일 직렬화 owner 거부/대여, 실제 World 배송 pin과 callback 중 반납 거부를 재확인했다. `Netstorm._initializeClientWorldStorage`는 Native 첫 대여 전에 Client Template 직렬화 owner를 결합하고 공유 서비스는 같은 Template을 넘긴다. typed 독립 경로를 Native 규칙으로 바꾸지 않았다. |

핵심4건 첫 실행이 통과했고 최종 관련 **웹 Node26/22 각173/173·Electron 각25/25**가 통과했다. 양쪽 lint·웹 대응표/분리9/9·Electron 대응표228행 원천 일치도 통과했다. 웹2행/EL1행은 note만 추가했고 분류/상태/base/모듈은 그대로다. 테스트 수는 추가하지 않았으므로 다음 전체 예상은 웹7,511·Electron4,055 그대로다. 실제 창/플레이는 실행하지 않았다.

첫 웹 명령은 표준 `--test-force-exit`을 누락했다. Node26은80.032초에173/173·종료0으로 완료했지만, Node22는 더 기다려야 하는 상태에서 정체로 성급히 판단해 소유 PID35180을 종료했다(종료1·완료 집계 없음). PID/부모/절대 실행 경로/생성시각/정확 명령을 확인했고 다른 Node26 대상은 이미 종료해 추가 종료는 거부됐다. 이 중단은 통과로 세지 않는다. 같은 전체 범위를 표준 옵션으로 다시 실행해 Node26 73.391초·Node22 110.315초에 각173/173·종료0을 확인했다. 원시와 중단 상태는 `extracted/owner-2887-*`, [집계](webpj-elecpj-session-owner-2887-20261222.json)에 보존한다.

차수 Electron11/3·Node26 3/4·Node22 2/8이다. 다음은 Electron 전체를 순차 수행하고 남은 CPP 계약/CRT 오라클 차이를 조사한다. E2882 LAN CRT15실패와 목표 전체는 미완료다.
