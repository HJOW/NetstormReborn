# E1817 실제 장기 가상 삭제기

2026-12-06. 실제 같은 장기 Graph·Neighbors·BaseDestroy와 현재 Native editor/boss를 빌리는 VirtualDestroy getter를 연결했다. 다리 거부를 포함한 공개 삭제 경로를 실제 C++ 라이브러리 관측과 대조한다. Native 제품 최초 활성화와 전체 자산 pre/post 구현은 후속이다.

## 구현과 범위

첫 getter는 실제 Native 전송과 보상 editor owner를 요구한다. C++ MSVC 공개 관측의 Graph→Neighbors→BaseDestroy 순서로 같은 부모를 얻으며 정상 구성 후에만 한 실행기를 게시한다. Source가 없는 독립 입력도 getter만으로는 최초 자산 비용을 요구하지 않는다. 표시 view 첫 오류도 그대로 전파한다.

실행기는 최초 이웃 프레임 사본과 같은 현재 Graph 물리를 사용한다. editor는 높은 DWORD까지 현재 값을 읽고 boss 역시 호출마다 현재 owner를 조회한다. 다리 VT에서만 editor/boss/abstract/buried 단락을 선택하고, 작은 Graph는 잘못된 프레임도 읽지 않는다. 단단한 다리는 장부·슬롯을 바꾸지 않고 false를 반환한다. 허용된 삭제는 실제 CommonDeletion 훅과 Root·Pool·장부를 사용한다. 일반 fresh와 prepared 뒤 실행기 정체성도 유지한다.

이번 관측은 공개 VirtualDestroy/공통 훅을 통한 가상10의 guard와 Root다. 첫 ProcessFormDispatch/Host 등록과 다리 전용 자산 pre/post, 전체83자산 완료로 합산하지 않는다.

## CPP 관측

- CPP 제품1448 `36f16c42a`, 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`.
- 공개 RawSurfaceStorage/VirtualDestroy 장치·실제 읽기 전용 GameAssets·RawSquidDestroyDispatch Root·Pool·Graph·Neighbors·보상·장부를 사용했다. private 메서드를 공개하거나 본문을 probe에 복제하지 않았다.
- 새 `virtual-owner-probe.cpp`·collector/CMake·독립 JS 입력과 TSV/JSON, 20행/5,076바이트. SHA `a8ad5aaa65591bff69be1d05816d99f10f0cc18e4f10f69d3224f93141305379`, 실행 파일 SHA `27b419991313f5b98d4fea5064e4608818260d2280e15db3eaf44888b6829bd3`, 최종 Source/CPP/라이브러리·원본 TARC/SHP·probe/collector/CMake/입력 자료 출처40개다.
- 실제 20행은 정상 Root·Native/editor 누락·Source 없음·view 예외, Graph4/5·hard/soft·높은 editor/현재 boss·abstract/buried·무효 Graph/프레임과 작은 Graph의 무효 프레임 단락, 최초 프레임 값 보존·구성 뒤 editor/boss 변경·prepared/일반 fresh를 다룬다. 같은 전체 슬롯 BYTE·Pool 반납·장부/Graph 물리·호출/첫 오류·getter 정체성을 독립 JS 입력과 비교한다.
- 최종 출처40개는 실제 컴파일/실행에 사용한 작업 파일의 SHA와 일치했다. Git 인덱스의 추적 출처는 기존 CPP와 CRLF/LF 정규화만 달랐으며 내용 차이는0이었다. 새 probe/collector/CMake/JS 입력은 LF로 고정해 인덱스와 같은 BYTE를 보존한다.
- fixture 자체의 정상 Root 반납/최초 비용과 실제 공통 부모 도달도 확인한다. 게임 World/Frame/SP/소켓 성공값을 합성하지 않았다. 기존 fixture는 바꾸지 않았고 초안20행은 out에 보존했다.

## 검증

반영 전1개 집중 그룹이 실제 장기 가상 삭제 getter 미연결로 실패했다. 반영 뒤 최종20행 집중1/1, 484.5515ms·Node22 v22.23.5 집중1/1, 651.3529ms·제품 관련11/11(공통 삭제·선택·보상·가상 삭제 5파일), 1.5255185초·웹 관련89/89(저장소·월드·전송·공장 4파일), 4.0324296초·양쪽 lint가 통과했다. 대응표/경계도 통과했다(웹1,160행 오류0·Electron226행 원천 일치·공유 표시57파일·직접 throw29곳/15파일).

양쪽 빌드(웹5,966,154·Electron6,895,119바이트)가 통과했다. 정기 전체는 E1816에서 마쳤으므로 이 단위에서는 수행하지 않는다(다음 정기 Electron E1819·웹 Node26 E1820/Node22 E1824). 웹 전체에 포함된 번들 신선도는 빌드에서 확인했다. 전체 검사 동안 제품/입력 소스를 고정하고 실제 창 검사와 동시 실행하지 않는다.

## 다음 작업

같은 장기 Depend/Gump·Content/수명과 현재 통지/pin, PostPop 전용 자원/표면 부모·나머지 기본 자산 pre/post와 여섯 통지·첫 Form/Host·Regular·현재 World·private writer·Client3장치/Native Session 및 제품 최초 설치/두 Ready가 남는다.

대응표226행(port114·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일은 유지한다. 원본/CD/다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
