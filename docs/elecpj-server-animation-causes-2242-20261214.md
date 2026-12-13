# E2242 — 서버 간헐천 프레임과 거주 구역 잔여 값

같은 E2238 실제 C++ 실행의 settled 전체 Session과 Native Options/압축 객체 기록을 판정한다. E2240의 같은 역할 C++↔JS 여섯 전체 Session 일치와 함께 사용한다. 이번 b9b1은 서버 TYPE122의+36과 TYPE89의+42를 대상으로 한다. 예측 영역 전체의 생성·후속 프레임과 Client 시각/장기 전역 판정은 b9b2·b9c에 남는다. 제품 게임 코드는 변경하지 않았다.

`cpp-lan-animation-audit.mjs`는 역할별 Native0x67의 실제87BYTE Options에서 기존 `missionOptionTypeCost`를 호출한다. 정적 TYPE 비용은2000이지만 이 전투의 옵션 index2는3000을 선택한다. 세 역할에서 옵션 비용은 관측 구간 내 같고 각 역할39개 간헐천의 현재 결정량/실제 비용 비율은0.75 초과/1 이하다. 현재 RegularProcess의 부모/Form/PID·사건0과 payload/시각 원문을 읽는다. 39×3=117개 모두 프레임이 실제 호출 횟수 mod17과 같다.

| 서버15015 | Host | Peer | Remote |
| --- | --- | --- | --- |
| 실제 호출 횟수 | 163 | 171 | 203 |
| 실제 프레임 | 10 | 1 | 16 |
| 현재 비용 | 3000 | 3000 | 3000 |

`RawAssetRegular.cpp`의 실제 Native 간헐천 사건0은 결정량 비율이0.75 초과/1 이하이면0~16의17프레임을 순회하고 다음 payload를float32 0.03으로 쓴다. 검사에서는 각 현재 C++ 슬롯의 별도 사본117개에 실제 JS `runNativeGeyserRegular`의 다음 사건0을 적용했다. 다음 프레임, 두 표시 갱신 통지와 반환float32 0.03이 모두 일치한다. 세 Client의 서로 다른 관측 시각과 호출 횟수를 같은 값으로 바꾸지 않는다.

거주 구역은 세 역할 각각 세 서버 객체를 확인했다. 서버15001은 세 역할 모두 현재 프레임1이지만 +42는 Host0, Peer/Remote1이다. 실제 Native 기록의 해당 압축 객체는 Host1736/1737의 송신, Peer977/Remote146의 수신이며 모두 명시 TYPE89/owner와 현재 프레임1을 담고 있다. 기존 `decodeCompressedSquid`가 만드는 임시35BYTE의 data 영역은0이다. 이는 압축 경로가 원문+42를 포함하지 않는 것과 구별한다. `RawSquidReceive`가 프레임을 쓰고 최초 Pop을 실행하면 `RawAssetPostPop::Residence`가 현재 프레임을+42에 기록한다. 수신 Client의1은 이 실제 첫 Pop 결과다. Host의 기존0은 begin부터 유지된다. 이후 관측에서도 각자 같은 잔여 값을 보존한다.

첫 판독 시 Host begin에 나중에 받은 거주 구역 두 슬롯도 있을 것으로 가정해 슬롯 누락 guard가 중단했다. 없는 초기 관측은null로 보존하도록 고쳤다. 다음에는 정적 비용2000을 현재 비용으로 사용해 비율 guard가 중단했다. 실제 Options87BYTE/제품 비용 조회기를 사용해3000을 읽도록 교정했다. 두 실패는 새 판독기의 관측 범위/입력 가정 오류이며 제품 결함으로 처리하지 않는다.

새 검사에는 실제 프레임/잔여 값과 옵션 비용을 바꾼 사본의 거부, 같은 입력의 반복 판정도 포함한다. 원문 fixture와 실제 게임 상태는 변경하지 않는다. 결과는 `extracted/e2242-animation-report.json`, 관련 기록은 `extracted/e2242-related26.log`·`e2242-related22.log`다. 새 집중2/2(737.6304ms) 뒤 손상 검사를 포함한 기존 링크·자산 정기/첫 Pop·압축 수신·전투 옵션 관련 Node26/22 각76/76(838.7384ms / 1,131.8290ms)이 통과했다. Electron lint·228행·경계56파일/직접 throw28곳도 통과했다. 게임 창/실제 공격·포획·희생·승리는 실행하지 않았다.

제품 번들은 E2240과 같다. 최신 정기 전체는 E2241의 Electron3,446/3,446·웹 Node26 7,357/7,357이다. 주기는 Electron1/3·웹 Node26 1/4·Node22 7/8이다. 다음2단위 뒤 Electron,3단위 뒤 웹 Node26,1단위 뒤 웹 Node22 전체를 수행한다. 다음 E2243은 예측 영역·Client 시각의 생성/후속 갱신 판정이다.
