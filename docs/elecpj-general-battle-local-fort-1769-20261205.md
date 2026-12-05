# E1769 자기 일반 Fort 로그인 부모 (2026-12-05)

EL-9e1c2c1의 실제 파일 선택→배지→현재 Player 생성→최소 CoreData→기술/덱을 같은 일반 Session에 연결했다. 명시 `GeneralBattleSessionLoginFront`의 등록된 2ah 수신기도 이 경로를 사용한다. 제품 World 공장은 Native 모듈 준비/완료가 연결될 c2d까지 기존 미연결 오류를 유지한다. 원격 이미지·전투 섬·제품 두 앱 Start 완료는 c2c2~d/c3/e에 남는다.

## 같은 실제 파일과 Player

`loadGeneralBattleLocalFort`는 같은 Runtime Objects/Pool·Template/장부를 기존 하위 부모에 빌린다. 파일 선택이 실패하면 배지/Player를 앞당기지 않는다. 배지 처리 뒤 현재 battleOwner를 다시 읽어 Player를 만들고, 선택된 슬롯의 최소 CoreData와 기술/덱을 읽는다. 이미 수행한 할당/쓰기와 실제 실패 접두를 되돌려 성공으로 보이게 하지 않는다.

공통 웹 Login에는 `clientFortDevices`와 `reloadFortForLogin`이라는 호스트 확장 연결점만 마련했다. 기본 네 장치의 기존 오류와 미션 동작을 보존한다. Electron의 일반 Login이 자기 Fort 장치만 덮어쓰며 웹에서 Electron 모듈을 가져오지 않는다. 실제 등록표/소유 대여로 2ah를 전달해 서버 입력에서는 revision 증가를, 클라이언트 입력에서는 자기 Fort 접두 뒤 미연결 이미지 경계와 revision 미확정을 확인했다. 반납된 Login의 파일 읽기도 거부한다.

## CPP 전체 관측

`RawCampaignSession::Impl::Login::LocalFort`를 실제 Client/전체 Session/Login에서 직접 호출했다. 제품 CPP 몸체는 수정하지 않고 임시 헤더의 private 접근 지정자만 public으로 바꿨다. 생성 헤더가 이 치환 이외에는 원문과 같은지 수집기가 검증한다. 포함 CPP의 마지막 커밋은 `798369eb46de2ba2c23119c185804a6c37822863`, Login.inc는 `84182644ad4805ae95e95e9a2b97df73f8decf81`이다.

고정 JSONL은 32사례, SHA-256 `3717c7b1b52b97a79cf981c3e6470933594007bba289345a67427ba89c2f260a`다. 실제 TEST01.fort/netstorm.tarc 입력, 실행 파일/Smacker·정적 라이브러리/직접 포함 소스와 재생 도구 해시를 함께 기록했다. 입력/출력을 마스킹하지 않고 다음을 대조한다.

- State720·Player1620·동맹324·Core/캐시/실제 alias·이름64·옵션87·시계와 표본2240BYTE, Zone·소유 token·난수/서버·모드.
- 배지6160·고정 Template 헤더180·전체 실제 manager276/파일명 BYTE·섹션 순서/현재 typed cursor와 섹션 저장소 전체 BYTE.
- 예약/비free SID의50BYTE 전체·Pool7카운터, owner별 타입3종256DWORD와 ownerFactories의 실제 count/용량/전체 저장소, 공용 providers/factories 목록·장부 flags.
- 이미 할당된 Deck352BYTE, Core 활성/serialization/선택/깊이·패치 진단·SP9와 실제 장치 호출/부분 실패.

CPP의 비활성 ownerFactories 꼬리는 생성 시 미정 값이다. 두 실행의 실제 저장소에 `0xa5a50000+owner`라는 동일한 명시 입력을 공급하고 count/포인터/용량을 유지했다. 입력과 결과의 전체 배열을 모두 비교하며 출력 정규화/빈 영역 제외를 하지 않는다. 관측은 Deck.Get 등의 지연 할당도 실행하지 않는다. SP9도 실제 분산 저장소에 동일한 알려진 입력을 쓰고 같은 두 RNG를 복원한 뒤 호출한다.

사례에는 빈/10·12·13BYTE CoreData·최소 cache 병합/복구 seed·known/owner 변경·editor/mission 관문·실제 파일 읽기 전후 실패·rank UI 실패·이름 일치/불일치 반복·한국어 파일명 BYTE·서명/빈 파일 거부·FullDeck·9슬롯 범위·현재 Core의 cache alias를 포함했다. TEST01 원본은 CoreData가 비어 있어 UI/Core 실패 집중 검사는 실제 읽기가 끝난 manager에 별도10BYTE 입력을 공급한다. 원본 파일 자체는 수정하지 않는다.

## 검증

최종 Node26 집중40/40(5.1012463초), Node22 집중40/40(5.4909375초), 관련195/195(16.1434625초)가 통과했다. 양쪽 lint도 통과했다. 새 관측 파일의 설명 주석을 바로잡은 뒤 JSONL32사례가 기존 수집과 BYTE 단위로 같은지 확인하고 최종 도구 출처를 고정했다.

대응표/경계13/13(35.119666초), 최종 Electron 대응표/경계6/6(1.2322365초)을 통과했다. 경계57파일·직접 throw29곳/15파일을 유지했다. 웹 운영 빌드80.957초·5,923,692바이트, Electron 렌더러47.361초/호스트11.540초·6,774,646바이트도 통과했다. 웹 번들 재빌드 BYTE 일치1/1(70.7754181초)도 통과했다. 정기 전체는 E1768의 Electron1231/웹 각7173을 유지하며 다음 정기는 Electron E1771, 웹 Node26 E1772/Node22 E1776이다.

첫 등록 수신 검사에서는 일반 수신기에 NULL 연결을 전달해 분배기가 정상 거부했다. 같은 실제 PacketConnection으로 교정했다. 첫 JSONL 시험은 결과 몸체에 메타 id/config까지 함께 비교해 실패했으며 실제 반환 계약의 input/result/error/events로 바로잡았다. 32사례의 실제 상태를 바꾸거나 차이를 제외하지 않았다.

이번 단위는 콘솔의 실제 Client/Session/파일 읽기와 Node 패킷 수신 검사다. 게임 창/프레임·OS 소켓·공격·사제 포획/희생·승리 검사는 실행하지 않았다. originals/originalCD는 읽기 전용으로 보존했다.
