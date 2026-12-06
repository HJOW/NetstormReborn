# E1798 ProcessForm 장기 헤더 owner

2026-12-06. EL-9e1c3b3b2b1b1 완료. Native 직렬화 분배의 선행 데이터 owner를 복원했다. 제품 최초 장치 설치/두 Ready는 미완료다.

## 변경

`GameAuxState`에 CPP `RawGameAuxState`가 소유하는 다음 현재 두BYTE를 추가했다. Gun3ah·Flyer39h·Sun38h·Wind74h·Rain73h·타이머7dh이며 프로토콜 초기값은 모두1이다. 기존 Dais6ah/건설37h/발사3bh/회전3ch와 다른 실제 물리다. 현재 writer가 매번 같은 뷰를 읽도록 공개 getter만 제공한다.

타이머의 선언 길이는 별도 unsigned32이며 BSS 초기값0이다. writer 반환 크기22+2count와 구별하고 최소4 비교 전에 WORD로 좁히지 않는다. JS 공개 setter는 unsigned32 표현 범위를 검사하며 실패 시 앞선 값을 보존한다. Path의 packetId30h·packetFlags1·packetLength DWORD0도 같은 장기 객체로 보관한다.

이 헤더들은 일반 초기화와 준비/일반 대여·반납에서 교체하거나 재설정하지 않는다. 기존 scalar descriptor/덤프 목록에는 추가하지 않아 해당 형식을 유지했다. 아직 `SerializeProcessForm`이나 실제 제품 장치 결합을 활성화하지 않았다.

## CPP 관측

실제 공개 RawGameAuxState와 같은 owner를 결합한 RawSurfaceStorage에서 창·프레임·Kernel·파일·소켓·음향 없이 관측했다.

- probe/collector/CMake: `elecpj/tools/native-process-headers-probe.cpp`, `native-process-headers-oracle.mjs`, `native-process-headers-oracle/CMakeLists.txt`.
- 자료: `elecpj/tests/fixtures/native-process-headers-cpp-20261206.tsv`와 JSON.
- 14행/748바이트, SHA-256 `fa2e322bae736b69ade3abcadfe79a0df66b0f5dd9bd2259392c5db974443f09`.
- 초기20BYTE·현재 DWORD/Path3필드, 서로 다른 뷰/같은 뷰의 주소 정체성, 현재값 변경 뒤 reset과 실제 Storage 준비/일반 대여·반납, 공유 owner 정체성과 독립 owner, 선언DWORD 경계6개를 보존했다.
- 같은 Storage의 실제 GameAux getter에서 대여 중 상태를 읽었다. 시험용 성공/모드 flag를 만들지 않았다.
- 실제 제품 소스/라이브러리·EXE/DLL·관측 코드/독립 JS 입력 SHA는 JSON에 기록했다. 작업 파일 SHA 전부 일치. 관측 도구와 독립 입력/TSV는 `.gitattributes`로 LF BYTE를 고정한다.

## 검증

- Electron 관련24/24, 61.471796초. 새14행과 장기 송신/Native26F·현재 제품 World/Runtime pin·Fort 복귀·TCP27h 접두를 포함한다.
- 웹 관련33/33, 2.8193804초. GameAux 기본값/폭/원본 PE·Storage와 기존 typed 송신을 검사했다.
- Node22 v22.23.5 집중2/2, 0.7185771초.
- 양쪽 lint/빌드 통과. 웹5,935,431바이트, Electron6,867,631바이트.
- 대응표/공유 경계13/13, 36.121381초.
- 번들 신선도1/1, 66.1713698초.
- 정기 Electron 전체1,582/1,582, 390.8543417초. 실패·취소·미실행·todo0이다. 다음 정기는 Electron E1801, 웹 Node26/22 E1800이다.

## 다음

이번 단위는 실제 writer가 읽을 장기 데이터만 선행 복원했다. 다음 E1799는 `RawSurfaceStorage.SerializeProcessForm`/`WriteDefaultForm`의 실제 파생 분배·현재 헤더·같은 예약·첫 예외/다른 Pool/미지 파생 거부다. 그 뒤 Client 장기3장치와 Native Session의 경로/주문 분기를 연결하고 첫 Factory/Host 앞에서 활성화한다. 원래 전체 TCP 초안의 양쪽 Ready와 후속 수명 기준은 그대로 남긴다.

Electron 대응표215행(port106·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)을 유지한다. 공유 경계57파일·직접 throw29곳/15파일도 유지한다. GameAux 웹 대응 행과 Electron storage partial 행에 새 owner 근거를 덧붙였다.

원본/CD·다른 채팅 변경 보존·push 금지와 사용자 공격/포획·희생·승리 검사 제한을 유지한다. 실제 GUI는 실행하지 않았다.
