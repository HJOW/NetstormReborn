# 1531 — Guide 검사의 실제 Source·World 수명 연결

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-2의 Guide 5실패는 검사 장치의 실제 Source·전체 World 소유권 연결 누락으로 판정해 교정했다.** 제품1529/11.01과 원본·패킷·저장 형식은 유지한다. [사례별 결과와 남은 목록](cpp-guide-source-1531-20261221-results.json)

## 원인과 변경

기존 검사 장치는 실제 Client 연결 장부를 사용하면서 독립 LocalMissionTransport만 만들었다. 실제 노드에서 Source를 조회할 수 없어 Guide 수명 단언에 도달하기 전에 5사례 모두 실패했다. 제품의 Source 보호 검사를 유지하고 검사 장치에 실제 Composite InternalMission 전송, Player/권한/시계 owner, Source 공개와 제품의 연결 종료 receiver를 연결했다. 노드1·9 각각의 주소로 조회한 Source의 장치와 coordinator가 그 전송과 동일한지도 추가 확인한다.

Session만 소유하던 장면은 전체 GameWorld를 shared owner로 유지하고 Session을 alias로 빌리도록 바꿨다. 접속을 지연해 실제 전송/World를 결합한 다음 실제 로그인을 진행한다. Guide 종료 때 기존 World·사용자 입력·일반 AI가 살아 있는지, State 정리 때 소유권이 반납되는지는 기존 단언 그대로 검증한다.

연속 미션 전환에서는 실제 State 정리가 client9를 닫은 뒤 server1의 종료 통지가 다음 프레임에 남는다. 검사 장치가 그 경계를 생략하고 바로 다음 로그인을 시작하면 연결 등록 진단182가 발생했다. 실제 정리 뒤 서버 권한0·Runtime 반납을 확인하고, 이전 노드 주소로 찾은 실제 Source에서 Flush/Poll을 실행해 제품 receiver가 종료 통지를 소비하게 했다. 연결 칸이나 성공 상태를 직접 쓰지 않았다.

전체 Client 팩토리를 먼저 적용한 중간 시도는 창 없는 장면에 Native 표면 초기화가 없어 별도의 보호 검사로 실패했다. 이 보호 검사도 유지했다. 최종 장치는 실제 같은 전송 부품과 Source를 조립하며, 전체 Client.Run·OS 장치 초기화까지 검증하는 장면은 아니다. 기존 외부 시계·비출력 로그 경계는 유지한다. 중간 실패 로그도 보존했다.

## 검증

Guide World 수명3사례와 Guide Release2사례를 각각 독립 실행해 모두 통과했다. Init의 이전 Session/Player/Kernel 보존, 세 번 연속 미션 교체, Guide 종료 뒤 실제 사제 선택·AI 반납 순서의 기존 단언을 유지했다. Init 재설치 관측은 renderer1·starting1·palette1·close2·modes2와 일치한다.

| 기존 콘솔 검사 대상 | 전체 결과 | 종료 코드 |
| --- | --- | --- |
| `netstorm_guide_release_tests` | 318사례: 303통과·15실패·144실패체크 | 1 |
| `netstorm_world_generation_tests` | 332사례: 317통과·15실패·144실패체크 | 1 |

두 대상의 실패 이름은 동일하며 1530의20실패에서 이번5사례만 제거됐다. CP-REG-2는 최초27사례 중12마감·15남음이다. 집중 전체는 계속 실패하며, 1514의 기본 CTest 전체5,484사례·77실패/237체크는 이번에 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_world_generation_tests netstorm_guide_release_tests --parallel 4
cpppj/build/bin/Release/netstorm_guide_release_tests.exe --filter CampaignGuideWorldLifetime
cpppj/build/bin/Release/netstorm_guide_release_tests.exe --filter CampaignGuideRelease
cpppj/build/bin/Release/netstorm_guide_release_tests.exe
cpppj/build/bin/Release/netstorm_world_generation_tests.exe
```

배포하지 않는 기존 콘솔 대상이며 `--list`는 등록 목록, `--filter <부분 이름>`은 선택 실행이다. 실제 창·TCP 상대·공격·포획·희생·승리나 다른 판본 검증은 추가하지 않았다. NETSTORM_USER_DATA는 extracted 아래 개별 경로다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1530 근거·제품 해시 불변을 확인했다. 최초·중간 실패와 최종 로그40항목은 Git 제외 `extracted/evidence/cpppj/cpp-guide-source-1531-20261221-evidence.zip`(62,610바이트, SHA-256 `f0a4209c71e9c8fc896ba1e108e787d091943c20d4319a4367508f9115cfbbf8`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다.

다음은 CP-REG-2c의 나머지15사례다. CP-REG-3/7·공통 번역·최종 ZIP과 기존 보류·사용자 확인은 유지한다.
