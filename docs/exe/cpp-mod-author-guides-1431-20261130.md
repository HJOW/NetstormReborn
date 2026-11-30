# MOD 제작 안내·예제·동봉 배포1431

2026-11-30, 작업/마지막 디컴파일 PC는 HJOW-Athlon이다. CP-MOD-5c1429 완료 → DN 최종 단계 계획1430 완료 → 이번 **CP-POST-MOD-2** 순서를 지켰다. C++ 제품은1428/11.01 그대로이며 DN1.274의 사용자 중지·구현 미완료도 유지한다. 새 C++ 빌드/원문 분석·수정·재디컴파일은 없다.

## 작성한 안내와 도구

- [한국어 제작 안내](../modding/mod-development.ko.md)와 [English guide](../modding/mod-development.en.md): 플랫폼 표, 처음 가져오기, 완전한 JSON 예제, manifest/정적 ES 모듈, 공개 API/입력/사건, 결정론·한도·격리·오류·INFO 보관, 저장/교체/초기화·LAN 해시와 고정 복구, 출처/고지를 설명한다.
- [hello-observer.nsmod.json](../../shared/modding/v0/examples/hello-observer.nsmod.json): 시작 경고로 진단 파일을 연 뒤 현재 공개 상태/참가자·선택/별도 난수를 기록한다. 입력 요청/전투/생산을 하지 않으며 두 문서에 같은 원문을 실었다.
- [validate_mod_package.mjs](../../tools/validate_mod_package.mjs): 실제 WB 검증기·고정 Acorn8.19.0으로 정적 검사만 수행한다. ID/버전/모듈 수·정규화 UTF8 SHA256을 출력하고 선택 출력 파일은 새 경로에만 쓴다. guest를 평가하지 않으며 게임 배포 실행에 Node.js를 요구하지 않는다.
- [압축 해제본 검사](../../tools/cpp_mod_package_smoke.py): 기본 관찰 예제 외 `--example hello-observer`를 선택할 수 있다. 실제 guest 계수/두 게임 시각의 차이·시작/후속 로그·정상 종료를 확인한다.

기존 CPP README·공통 API/LAN·WB 관리 안내에서 두 문서로 연결했다. DN 작업판에도 실제 지원 미구현 상태와 제작 문서 연결을 남긴다. LAN 기계 계약의 옛 pending 상태 메타데이터를 CPP1429 완료/DN 대기로 고쳤으며 wire/API·실행 자산 바이트는 바꾸지 않았다.

## 검증

두 안내는 동일11개 명시 앵커·동일2개 코드 블록을 갖는다. JSON 블록은 실제 예제와 값이 같다. root10/명령7/사건4·허용 키·공개 오류와 주요 바이트/시간 한도를 계약 JSON으로 대조했다. 소스 안내 상대 링크32개와 ZIP 안내의 동봉 링크20개가 모두 존재한다.

Node26.13.0/실제 WB·Acorn으로5경계를 확인했다. 정상 예제0, 모듈 최상위에 의도적 throw가 있어도 **비실행** 정적 검사0, async 구문 거부1, 중복 JSON 키 거부1, 기존 정규화 출력 덮어쓰기 거부1/원문 보존이다. 생성한 정규화 예제의 SHA256은 `1bd9ad8bf39dd07c799df6e6c54b6dfd8c03376c5397a19eaac6663c8013181a`다. CPP 기존 계약3/3·LAN 구성11/11도 새 메타데이터에서 통과했다.

최종 ZIP 한글 경로 압축 해제본에서 동봉 예제를 제품 Store로 적재하고 Tutorial2 실제 브리핑 입력 뒤3.199게임초 대기했다. guest 생성/등록/시작 각1·활성1, 실제 로그에 미션/후속 RNG 표본, 종료0을 확인했다. 이 단계에서 MOD 파일 선택기를 새로 검증했다고 세지 않는다. 검사기가 정규화 Store 파일을 준비하고 제품이 재검증하는 경로이며 실제 OS 선택기/가져오기/교체는 [1410](cpp-modding-management-1410-20261130.md)의 기존 범위다.

## 배포와 보호

`extracted/cpp-mod-guides-1431/NetstormReborn-11.01-cpppj-final.zip`은 **208,012,387바이트·2,136항목**이며 SHA256은 `d5e4d7b85c0d65d13f2940667af3ce298f43850f27ec552362c4008c84aa53cc`다. EXE는1428의 `f23741a0202aa3e2a8a7670a407cc5285d74b8a48697a06f363759dafcea035a` 그대로다. 두 제작 안내와 hello 예제를 새로 동봉했다. 이전 ZIP1429와 다른 기존 항목은 BUILD_INFO/루트 README/예제 README·LAN 계약 상태뿐이며 실행 코드/API/고정 수학/파서/게임 자산은 같다.

배포 스크립트는 문서의 동봉 자산 링크를 실제 ZIP 상대 경로로 바꾼다. 미동봉 저장소 근거는 `source checkout` 경로 설명으로 남겨 깨진 링크를 만들지 않는다. JSON/JS 예제는 치환하지 않는다. 사용자 MOD는 수집하지 않으며 기존 전체 크기/SHA256·중복/필수 경로 검증을 유지한다.

실제 실행 전후 설치2,136파일·보호3,232파일·이전 실행 자료1,393파일이 해시 불변이다. AGENTS/원본/CD·루트 README 개요를 수정하지 않았다. 전체 감사는 [mod-author-guides-1431.json](../../cpppj/mod-author-guides-1431.json), 원시 자료는 `extracted/cpp-mod-guide-validation-1431/`·`extracted/cpp-mod-guides-1431/`에 있다.

사용자 지정의 구현·문서·허용 검증은 마쳤다. 기존 D1/CD·D8/글자 확대 보류, D4 재현 자료·사용자 직접 확인, 다른 OS/ARM·실물 LAN·물리 입력·자연 완주는 기존 인계 범위를 유지한다. 이 문서 작업이 DN 재개·WB 추가 구현을 뜻하지 않는다.
