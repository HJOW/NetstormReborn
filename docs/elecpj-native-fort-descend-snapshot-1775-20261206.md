# E1775 같은 Native Client의 FortDescend·전체 저장

EL-9e1c2c4a를 완료했다. 같은 Native Client의 지도/Template 준비와 전체 Fort snapshot·파일 작성을 연결했다. 실제 입력(c4b)·LAN/메타 제품 접속 마감(c4c)은 남는다. cpppj 제품1448 `36f16c42a`의 `UberGump.cpp` Native 분기에서 `PrepareNativeFortDescend(..., SnapshotNativeFortSlot)`이 실행되는 순서가 기준이다.

`prepareNativeFortDescendSnapshot`은 기존 준비 몸체를 실행하고 마지막 callback에서 현재 `client.saveFortSnapshot(slot, false)`만 선택한다. 준비 전 저장 장치 유무를 검사하거나 지도/Template 쓰기를 되돌리지 않는다. `NetstormNetworkClient`와 같은 Client facade에 이 API를 연결했으며 실제 Gump Route와 전체 `NativeFortSnapshotCall`·보호 파일 장치를 사용한다. 기존 callback형 `prepareFortDescend`의 계약은 유지한다. World/loaded·Meta·로그인 성공 상태를 추가하지 않는다.

CPP의 FortDescend 입력 caller는 JoinTestBattle·ViewMeta에 있으므로 c4를 a(동일 Client 준비/전체 저장), b(실제 입력), c(제품 접속 마감)로 나눴다. 일반 LAN State7의 기존 전체 저장(E1765)에 임의의 FortDescend를 추가하지 않는다. `NativeJoinTestBattle`은 c4b에 배정해 미배정 mp todo를14→13행으로 줄였다(상태 판정은 아직 todo).

## CPP 관측

관측기는 실제 Client·CampaignTemplateStorage·RawSurfaceStorage·빈 RawButtonControls 등록표·EditorFiles를 구성하고 실제 `PrepareNativeFortDescend`의 최종 callback에서 공개 `SnapshotNativeFort`를 호출한다. 형식256개·프레임160칸·3×2 지도·중립 섬0과 서로 다른 두 Template는 명시 입력이며 게임 결과를 합성하지 않는다. JS도 같은 물리와 실제 빈 ClientGumpRoot·메인 EditorFiles를 사용한다. 게임 Run/Frame·창·소켓·실제 음향이나 원본 쓰기는 없다.

정상·마지막 지역·읽기 전용·음수/20/127 지역·짧은 Territory·owner9·진단 중 owner 교체·미션 저장 실패/재시도·실제 대상 경로의 디렉터리 충돌·반복·섬 부재·Fort 모드0의15사례/17호출을 대조했다. 전체35섹션×두 Template·헤더/현재 노드·반환6BYTE·지도/섬 전체·현재 owner/모드·공유 직렬화 버전·난수·경고와 두 작업 파일의 존재/전체 BYTE를 기록한다. 부분 실패도 생긴 그대로 남긴다.

고정 자료는1,480행·198,300BYTE, SHA-256 `0ae47d4cce662eac1a722f529ad55e1b0b18bcb07180c4752d67b0b05ccedfb6`이다. CPP 콘솔의 읽기 전용 경고1행도 원문에 보존하고 정확한 문자열/위치/횟수와 해당 사례의 warning BYTE를 따로 검증한다. 나머지1,479행의 모든 열을 비교하며 큰 문자열의 오류 출력만 첫 차이 위치로 제한한다. 수집/재생·직접 CPP 부모/관련 소스·정적 라이브러리·EXE/DLL 해시를 함께 저장했다.

관측기 CMake의 원본 Snapshot 소스 경로를 복구했고, 검사 helper의 `finally` 직접 예외를 경계 검사/정리 함수로 분리해 lint를 통과시켰다. 재수집 전 자료는 `elecpj/out/e1775-before-{cleanup,comments}.tsv`에 보존했고 최종 데이터 해시는 처음과 같다. 기존 fixture는 바꾸지 않았다.

## 검증과 범위

CPP15사례/17호출 집중은 Node26 1/1(1.8905662초)·Node22 1/1(2.1059004초) 통과했다. 실제 App/Client의 새 facade·Gump Route·보호 파일 저장과 반납 차단1/1(4.9081409초), 관련 전체35/35(16.8092186초), Electron lint와 운영 렌더러72.079초·호스트42.512초 빌드를 통과했다. 번들은6,777,484BYTE이며 Git 제외다. 대응표211행과 경계57파일/직접 throw29곳·15파일도 유지한다.

실제 App 검사는 World 없는 일반 Fort 준비 뒤 같은 Template/지도·Gump/파일 owner를 사용한다. Route가 파일 생성보다 먼저 실행되고 전체 snapshot이 TypeNames·Money·Territory를 기록하며 기존 다섯 State 배열과 World 부재를 보존함을 확인했다. 전체35섹션/파일 바이트의 CPP 대조는 위 독립 입력 관측이며 실제 게임 창·제품 JoinTestBattle·ViewMeta·LAN Start 완료를 뜻하지 않는다. 해당 caller와 Source/State7 인계는 c4b/c·c2d/c3·EL-9d/e에서 이어 검증한다.

웹 소스/추적 번들은 변경하지 않았다. 다음 정기 전체는 웹 Node26/22 E1776, Electron E1777이다. 검증 로그는 `elecpj/out/e1775-*`에 있다.
