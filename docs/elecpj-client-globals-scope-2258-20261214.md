# E2258 — Session 덤프 밖 장기 Client 전역의 범위

E2254~E2257의 LAN 동일 입력 대조에서 아직 비교하지 않은 장기 저장소를 식별했다. 기준은 현재 `cpppj/src/client/ClientMain.h`, `ClientGameplayGlobals.h`, `o/RawGameAuxState.h`, `RawSurfaceWorld.h`의 실제 소유자와 `SessionStateDump.cpp`의 출력, E2246의 `observed-client-globals.cpp`다. 필드별 주소·폭·대응 접근자·대조 필요 여부는 [별도 목록](elecpj-client-globals-fields-2258-20261214.md)에 기록한다. 목록 작성은 같은 입력의 실제 값 비교를 완료했다는 뜻이 아니다.

기존 Session 덤프는 프레임/게임 시각, 두 난수, SID 풀 메타와 전체 해시·사용 슬롯, Player/동맹, 9소유자 SP 값 비트, Graph, 비용·TotalMade, 커널 프로세스를 포함한다. 비어 있는 슬롯의 바이트는 해시로만 요약하며, AI 행은 테스트 AI 활성일 때만 추가된다. E2246의 같은 요청 전역은 지형 변형 99칸·분류 255칸과 SP 물리 288 DWORD/순열/offset이다. E2251~E2253은 별도의 관측으로 활동·저장·캡처 기한과 주변음 일부를 비교했다. 따라서 이들 결과가 아래 소유자 전체의 일치를 증명하지는 않는다.

## 추가 비교 범위

| 장기 소유자 | 게임 영향과 현재 관측 | 판정 |
| --- | --- | --- |
| `RawGameAuxState` / `GameAuxState` | 자원·간헐천·승패/주문 기한, 군도/건설/포획 옵션, 현재 TYPE·사건·진단·좌표. 웹 공개 필드 106개 중 `totalCost`만 Session `totals`가 직접 출력한다. | 나머지 현재 값과 원래 폭을 같은 입력에서 비교한다. float/double은 비트로 보존하고 0으로 강제하지 않는다. |
| GameAux의 배열·패킷 | 7개 미션 설정, 장식 TYPE 4개, 주문 TYPE 3개, 중앙 좌표 2개, 타입 사용 256바이트, 각 생성자 헤더/길이, `RawSquidTransmissionState`의 2,048바이트와 압축·삭제·대상 전역. 전송 패킷 원문만으로 현재 버퍼 전체가 같다고 볼 수 없다. | 실제 필드와 버퍼를 따로 관측한다. 이미 송신한 길이와 미작성 잔여 바이트는 구분해 차이를 숨기지 않는다. |
| GameAux 밖의 관련 C++ 칸 | `ResidenceMaximumScan`은 C++ GameAux와 JS 표면 저장소의 장기 진단, `ContentIncomeHeader`는 내용물 수입 송신 헤더, `BuildReplayProcessType`은 별도 기록 재생 경로다. | 일반 LAN에서 실제 사용하는 값과 진단을 확인한다. 선택하지 않은 기록 재생은 다른 시작 상태에서 별도로 판정한다. |
| `ClientGameplayGlobals` | 마나 반경·전체 덱·영역 세대·전투 시계·표시/제한/진단·서버 포트 등 22개 공개 필드, 4개 마나 범위, 권한 2개, 87바이트 옵션, 사제 벽시각 기한 9개. | 같은 역할/시점의 현재 값을 비교한다. 이미 Session에 간접 반영된 효과와 전역 원문은 구별한다. |
| Gameplay 하위 owner | Player 전역, `CursorDropState`, 선택/강조 목록, finder, 미션/world, 에너지, 카메라 snapshot·목표, AI/SID 진단. 같은 Player 기록을 덤프했어도 이 별도 전역 전부를 출력하지 않는다. | 게임 판정·다음 입력·복구에 쓰이는 현재 논리 값과 목록을 비교한다. 포인터 값은 역할·존재·소유 관계로 확인한다. |
| `RawSurfaceStorage` | SID/Graph/장부 일부는 덤프되지만 TYPE/프레임의 가변 내용, 공간 Hash·spot, 섬과 SID 목록, 공장·건설·주문·내용물·공통 프로세스의 장기 상태는 전부 포함되지 않는다. | 실제 시작에서 변하거나 후속 결과에 쓰이는 물리·목록을 비교한다. 자산 파일의 불변 내용은 같은 입력 해시로 확인하고 호스트 함수/주소는 숫자로 비교하지 않는다. |
| `ClientConstructionGlobals` | 배치 기준·충돌/권한·추가/제외 목록, 섬, 영역 도장/투표, 무작위 배치와 보상 상태가 Session보다 오래 산다. | 현재 원소와 유효 범위, World 대여/반납 후 수명을 비교한다. 새 배치 결과를 기존 입력에 넣지 않는다. |
| `ClientLocalStateGlobals` | 5개 144바이트 State, Zone과 패킷, 연결·복구 owner/토큰, CD/메타 상태, 시계 동기화 표본, 255개 생산 경고와 여러 벽시각 기한. E2253의 세 기한은 이 전체의 일부다. | 같은 상태 전이에서 게임에 읽히는 값과 표본을 비교한다. 포인터 대용 토큰·OS 시각은 실제 입력과 의미별로 판정한다. |
| `ClientRandomGlobals`·`ClientSubscriberGlobals` | 게임/CRT 현재 상태는 덤프에 있지만 모드·Fort 핵심 시드·Subscriber 최초시드 및 이름/식별 전역은 별도다. | 같은 원시 입력 뒤 나머지 현재 상태와 사용 관계를 비교한다. 임의 시드를 대입하지 않는다. |
| `ClientPlayerRecords`·`ClientCoreDataGlobals`·`ClientFortGlobals`·`FortTypeConversionStorage`·`RawFortBadgesGlobals` | Player 기록 일부는 덤프되지만 현재 Core/캐시, Fort 이름·목록, 변환표와 배지의 장기 수명은 별도다. 시작·저장·덱 선택에 영향을 준다. | 현재 선택·내용과 대여 관계를 비교한다. 저장 Deck의 실제 항목은 b10, 다른 Factory/상태는 b11에서 자연 입력으로 별도 확인한다. |
| `ClientConnectionGlobals`·`ClientConnectionActivityGlobals`·패킷 등록/기록·복구 owner | 같은 실행의 소켓/패킷과 상태 전이 효과는 재생했지만 연결 표·활동 표·큐/저장 owner 전체를 Session 덤프가 쓰지는 않는다. | 현재 LAN에서 사용한 논리 표와 다음 동작에 필요한 상태를 비교한다. 재접속의 서버 내부·메타 UDP 수명은 기존 i3a3c에서 이어서 확인한다. |
| `ClientKencloudGlobals`·`ClientColorSortInput`·`ClientRendererFrame`·`ClientCaptureSequence`·카메라 | 구름/팔레트·카메라·화면/캡처 상태는 게임 논리와 표시 갱신에 영향을 줄 수 있다. 일부 프레임/시각·화면은 별도 검사했다. | 같은 장면에 영향을 주는 현재 논리 상태를 확인하고 화면 픽셀·캡처·소리는 해당 표시/음향 작업에서 검증한다. OS 핸들과 장치 주소의 숫자 동일성은 요구하지 않는다. |
| `ClientHtmlWindowGlobals`·`ClientChatWindowGlobals`·`ClientChatManagerGlobals`·`ClientNsInfoGlobals`·`ClientChallengeGlobals`·`ClientStaticStrings`·`ClientDotCommandGlobals` | 현재 창/문자/채팅/메타·명령 상태는 메뉴·입력·네트워크 동작에 영향을 줄 수 있으나 Session 덤프 밖이다. | 이 LAN 장면에서 활성인 논리 상태와 입력 큐 효과를 비교한다. 미사용 메타·복구·채팅 수명은 해당 열린 작업에서 따로 확인한다. |
| `ClientCdGlobals`·설정/VFS·언어/글꼴·오디오·Win32 장치 | 시작 입력과 제품 기능에 필요하지만 각 OS 파일 경로·장치 핸들은 원본 주소와 일치할 수 없다. | 같은 실제 시작 설정/자산과 선택 결과를 확인한다. 디렉터리·글꼴·오디오·플랫폼별 동작은 별도 작업에서 검증하고 메모리 주소를 비교하지 않는다. |

웹 `GAME_AUX_FIELDS` 가운데 `gumpFormType`, `contentFormType`, `contentUnpopEvent` 세 값은 C++ GameAux의 같은 이름 접근자가 아니다. 각각 Native 표면의 `containedGumpType`, Gameplay finder의 `containedType`, Session의 `contentUnpopEvent` 및 별도 표면 `containedUiEvent`의 실제 사용 관계를 확인해야 한다. 같은 이름이라는 이유로 합치지 않는다. `savedGeyserCount`와 `SpellCount`는 C++에서 같은 DWORD의 별칭이다.

다음 b9c3d2에서는 이 목록의 게임 영향이 있는 원래 값과 같은 입력의 대응 위치를 직접 관측한다. 수집되지 않은 이전 실행의 전역을 새 실행 자료로 소급하거나, 포인터·초기 할당 잔여를 결과에서 역산하지 않는다. E2254에서 최초 SP `Get`은 쓰기 전 0과 다를 수 있으므로 다른 시작 상태에서는 첫 읽기와 쓰기 순서도 확인한다.

## 검토

웹 `GAME_AUX_FIELDS` 106개와 `CLIENT_GAMEPLAY_FIELDS` 22개의 이름·주소·폭을 현행 소스에서 추출하고 C++ 접근자와 대조했다. 총 비용을 제외한 현재 필드의 실제 값은 아직 미관측이다. C++ 전용·다른 소유자·배열/버퍼는 필드 표 밖에 따로 기재했다. 기존 E2256·E2257의 애시드/Native 비행체 역할 수정은 목록화 과정에서 발견한 실제 결함이며 별도 문서와 검사로 마감했다. 이 단위는 문서와 목록만 추가하며 게임 실행이나 제품 동작은 바꾸지 않는다.
