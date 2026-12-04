# E1700 — MOD LAN 구성과 전투 사본 (완료)

ModLanConfig.cpp/.h와 ModLanSnapshot.cpp/.h의 구성 해시/제한 wire/거부 비교/전투 사본을 Electron 모듈에 이식했다. 활성 모드만 원래 WB 정규화 UTF-8 원문 전체로 해시하고 ASCII id 순서로 정렬한다. 검증 package 사본과 normalized JSON의 값 일치를 확인하며 caller의 필드 순서/원문/목록을 바꾸지 않는다. 신뢰 API/수학 원문도 길이 접두와 고정 runtime 표식으로 합쳐 해시한다. 빈 활성 목록은 runtime64자리0이며 신뢰 원문을 읽거나 전투 사본에 보유하지 않는다. Snapshot은 원문/신뢰 자료/같은 구성의 깊은 값 사본을 고정한다. 모드 entry/VM/게임 RNG는 실행하지 않는다.

본문은 NSML/version1/API0.1.0/stdlib-fdlibm-js-v0/peer-local-input-v1·runtime32BYTE·정렬 목록이며 뒤32BYTE digest를 붙인다. 수신4096BYTE/활성8개/각 문자열·원문 상한과 profile/정렬/중복/digest/뒤 BYTE를 검증한다. 비교는 목록→정확한 버전→정규화 원문→실행 원문 순서로 고정 코드/id만 보고한다. SHA-256은 브라우저 동기32비트 구현이며 Node API/외부 호출을 사용하지 않는다. 원문의 CNG 대신 동기 순수 JS 해시를 쓰는 플랫폼 적응이다. 실제 Node SHA와 padding55/56/63/64/65·여러 블록·한글/NUL·65537BYTE를 대조했다.

기존 공통 Python 독립 정상4구성/악성17구성/해시4벡터를 유지했다. 정상4개는 빈 목록/한글 메타데이터/역순2개/최대8개 전체 wire/digest를 비교하고 모든 잘린 접두/뒤 BYTE를 거부한다. 추가 CPP console 도구는 실제 CNG/Make/Encode/Decode를 실행해 같은 전체29관측(해시4·wire4·전체 접두 거부4·악성17)을 채집했다. Fixture SHA 1a6a728121f3bb67fd0126f96ef3b10c1d7fafe8f861313e053b35eadc5e1a06, CPP 본문 SHA a00f4ab9b703c73a843f71939b4822a784365c263e9032de6813a0af3e9238f8, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. 기준 체크아웃 9580902335535eccdfbb32b25b04b32f8f108d2a, MSVC19.52/VisualStudio18 2026 x64다. tools/native-mod-lan-config-oracle CMake와 mod-lan-config-oracle.mjs EXE 새TSV로 관측을 재생성한다. 게임 창/실제 게임은 실행하지 않는다.

구성 집중파일6개를 포함한 관련22/22(최종2.0519426초)·lint를 통과했다. 정기 웹 Node26 7,143/7,143(708.7248277초), 실패/취소/미실행0을 순차 실행으로 통과했다. 대응표210행과 경계 검사도 통과했다. 최초 로그 경로를 존재하지 않는 webpj/out/루트out로 잘못 지정한 두 번은 실제 테스트가 시작되지 않았고 통과 횟수로 세지 않는다. elecpj/out 절대 경로를 확인한 뒤 실제 Node26 전체를 시작했다. 웹 소스/번들은 E1696 뒤 그대로 고정했다. 다음 정기 웹은 E1704 Node26→Node22다. 다음 Electron 전체는 E1702이며 이번에는 관련 검사/lint만 한다.

MOD 입장 codec·고정 policy/실제 TCP 제어 wire/대기 제한/거부/World 인계·제품 Client 결합은 후속이다. 본 단위는 구성/전투 사본만 완료하고 LocalTcpTransport 전체는 partial을 유지한다. ModLanConfig/ModLanSnapshot은 대응표 밖 LAN 신규 파일의 EL-9f 추적에도 반영한다. 원본/CD·웹 공통 소스/번들·다른 세션 DN 파일은 수정하지 않았다.

Git 제외 근거는 elecpj/out/e1700-{focused-first,related,lint-first,lint,native-build,oracle,web-node26}.log다.
