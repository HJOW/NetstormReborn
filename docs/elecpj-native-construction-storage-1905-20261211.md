# E1905 — Native 건설의 장기 저장소 뷰

2026-12-11 HJOW-Athlon. 선행 `212dd5a28` E1904. `EL-9e3c1i3a2b`를 저장소 뷰(b1), 현재 Player 조회와 Native 본체(b2), 장기 전역·장치·배치/영역·제품 결선(b3 이후)으로 나눠 b1을 완료한다. 전체 ClientConstructionGlobals는 아직 미완료다.

## 구현

CPP `RawSurfaceStorage::PlacementAssets`와 `BindConstructionCore/Runtime`의 Native 오버로드를 대조했다. 실제 Native 장치와 같은 GameAssets Source가 있을 때만 배치 프레임·핫스폿·기하를 한 번 구성한다. World 생성/대여·난수 소비·물리 초기화는 실행하지 않는다. 실패한 구성은 보관하지 않으며 같은 표시 진단과 checking 변경을 반영한다.

Native Core는 같은 Pool/hash/spot/TYPE/프레임/장부/ownerMode/Factory/Owner/Building/VirtualDestroy/SurfaceLifetime/BridgeState 13부품을 직접 빌린다. Runtime의 생성·Pop·삭제·mutable 방송은 World가 아닌 장기 저장소를 참조한다. Native World를 통한 선택도 같은 경로를 사용하고 독립 typed는 기존 World 경로를 유지한다. 현재 Player 조회와 World 없는 Native 건설 본체는 다음 단위다.

## 검증

실제 10.78 자산으로 lazy Source·진단 갱신·대여 전 물리 보존·Source/typed 거절·13부품 정체성·World 반납 뒤 실제 TYPE75 생성과 같은 mutable 방송을 검사했다. 처음에는 검사 저장소의 editor/표시 장치를 연결하지 않아 기존 Native 관문에서 실패했다. 실제 장기 Reward/삭제/표시/직렬화 장치를 연결해 제품과 같은 선행 조건을 갖췄다. 외부 효과를 성공값으로 대신하지 않았다.

장기 저장소/기존 typed 건설/저장소25/25·2,107.3738ms, Node22 동일25/25·6,759.8653ms가 통과했다. 제품 설치/최종·PostPop 위임12/12·20,284.6756ms도 통과했다.

실제 두 Client의 인수·63h 복원·받침9개 TCP 검사 첫 병렬 실행은3건 모두 실패했고, 빌드·번들 검사 종료 후 단독 실행에서는 인수/복원2건이 통과하고 받침 수신이 실패했다. 송신 조사에서 제품 현재 Player 갱신 버퍼와 세 전송 장치의 버퍼가 서로 다른 기존 결선 오류를 발견했다. 한 버퍼를 공유하도록 수정하고 설치 뒤 활성 비트 변화 회귀 검사를 추가했다. 이후 실제3/3·21,980.6271ms, 설치6/6·3,287.2997ms가 통과했다. 최초 부하 상태의 seed/선택 기대 실패도 이력으로 남기며 정상 결과를 주입하거나 기대값을 완화하지 않았다.

최종 소스의 양쪽 lint/build가 통과했다. 웹112,379ms·6,082,369바이트, Electron 렌더러90,150ms·호스트20,200ms·7,540,313바이트다. 웹 운영 번들 일치1/1·80,062.4335ms, 최종 빌드 뒤 Node22 제품 설치6/6·11,179.8237ms 및 실제 받침 TCP1/1·9,489.0397ms(전체 프로세스16,136.9935ms)가 통과했다. 웹 대응표1,160행·오류0, Electron227행·원천 일치, 경계57파일·직접 throw28곳/15파일도 유지한다. 이번 단위는 집중 검사이며 전체 정기 검사는 추가 실행하지 않았다. 다음 차례는 웹 Node26 E1906·Electron/웹 Node22 E1907이다.

## 중지와 재개

사용자가 진행 중인 단위 완료·문서 반영·git 커밋 뒤 목표 일시 중지를 요청했다. E1905까지 마감하고 다음 i3a2b2는 시작하지 않았다. 다음은 RawConstructionPlace의 현재 Player 선택, RawPlayerGeyserBounds의 deferred 조회/BoundsRecord, RawCampaignConstructionBindings의 runtime.players·Native 본체다. RawLocalGeyser는 이미 deferred/currentPlayers·playerBoundsRecord 하위 계약을 제공하므로 새 연결에서 이를 사용한다. 이후 장기 ClientConstructionGlobals와 제품 선행 guard, Carrier15F, 실제 초기 배치·세 Client 재접속으로 이어 간다.

E1903/1904의 실패 초안·공유 풀 총수 차이/TYPE122=0은 원인 미확정 상태를 유지한다. 임의 공유 필드 마스킹·성공/Ready 주입으로 완료 처리하지 않는다. 다른 스테이지의 공격/포획·희생·승리 재현은 기존 사용자 제한을 따른다. 검사 세션은 모두 종료/결과 수집을 마쳤다.
