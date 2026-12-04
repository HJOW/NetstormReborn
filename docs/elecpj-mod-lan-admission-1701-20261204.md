# E1701 — MOD 입장 합의 codec (완료)

ModLanAdmission.cpp/.h의 원본 Native 프레임 앞 제어 합의를 Electron 모듈로 이식했다. 생성 당시 역할/유효 offer/비교 rules/실제 단조 시작점을 값 사본으로 고정한다. 요청→수락→확인의 분리된 phase와16BYTE magic/kind/길이 헤더를 사용하며 config4096+정수12BYTE 상한을 지킨다. 미송신 접두에 실제 양수 send만 적용하고 Wanted 이하 실제 양수 recv만 소비한다. 이 클래스는 실제 OS/원본 분배기/guest를 호출하지 않는다.

목록/버전/본문/실행 원문 비교와 양쪽 verifyBattle/verifySeed·상대 flags를 적용한다. 허용한 새 접속은 호스트의 최초 seed/전투 값을 채택하고 확인 응답에는 같은 digest32BYTE/전투/seed를 돌려준다. incoming 거부는 제한 응답의 실제 송신 완료 뒤에만 Failed이며 outgoing은 확인한 고정 원인/id만 보존한다. 임의 오류 문장/개행 ID/미지원 코드·profile·flags·과대 헤더·단계 오류는 invalidAdmission이다. 문자열 정규식은 마지막 개행을 허용하지 않는 전체 일치로 검사한다.

빈 outgoing 프로필의 기존 경로는 즉시 Ready이며, incoming 빈 프로필은 원본 선행2BYTE를 한 번만 반환한다. 활성 프로필은 같은 원본 경로를 protocolRequired로 거부한다. 실제 UINT64 경과15000ms 이상에서만 대기 실패하며 게임 시계/일시 정지와 독립적이다. source uint64 뺄셈의 underflow/wrap도 BigInt mask로 유지한다. 소켓 connect/offer 준비에 이 시작점을 적용하는 owner 결합은 E1702다.

CPP console 실제 codec15관측의 전체 양방향 제어 wire·양쪽 Ready/Failed/원인/id/합의 seed를 대조했다. 1/3/65535BYTE 분할 성공3·구성 불일치4·전투/양쪽 seed 조건3·비교 완화1·확장 빈 프로필1·기존 빈/활성 호환2·시간 경계1이다. Fixture SHA c3855890aa35c86ed94107ae1b7c07d6825cf04f4a0668cb23d89690c25c0817, CPP 본문 SHA b123a88664cd89d95b4d7c7cecf0b3e18b5c5853b03de57d2afee555c1fa7303, 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73. 기준9580902335535eccdfbb32b25b04b32f8f108d2a, MSVC19.52/VisualStudio18 2026 x64다. 도구는 tools/native-mod-lan-admission-oracle CMake와 mod-lan-admission-oracle.mjs EXE 새TSV다. 실제 게임/창은 실행하지 않는다.

집중파일7개를 포함한 관련29/29(1.1470555초)·lint·대응표/경계 검사를 통과했다. 생성 후 caller offer 변경·잘못된 IO/정수·시간 정확한 경계/역행·과대 헤더/임의 거부 코드/개행 ID도 확인했다. native 도구 최초 빌드에서 두 관측의 before 지역 이름이 겹친 선언을 timeoutBefore로 분리했으며 final 빌드/채집/대조는 통과했다. 실패 빌드 뒤 EXE가 없어 실패한 최초 채집은 통과로 세지 않는다. 기대 wire/공통 벡터는 바꾸지 않았다.

E1700 정기 웹 Node26 7,143/7,143(708.7248277초) 뒤 변경이며 웹 공통 소스/번들은 그대로다. 사용자 지시대로 다음 Electron 전체는 E1702(이번 세 단위 묶음의 세 번째), 정기 웹은 E1704 Node26→Node22다. 실제 TCP 고정 정책/OS 제어/offer 대기/거부/초기 복제 반납/재진입/World 인계와 게임 Client 결합이 남는다. LocalTcpTransport 전체는 partial을 유지한다. 원본/CD·다른 세션 DN 변경은 수정하지 않았다.

Git 제외 근거: elecpj/out/e1701-{focused-first,related-first,related-final,lint-first,lint,native-build,native-build-final,oracle,oracle-final}.log.
