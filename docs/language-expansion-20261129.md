# 6개 언어 확장 — 원천 조사와 공통 자료

## CP-LANG-1 원천 조사 완료(1392)

작업·마지막 디컴파일 PC는 HJOW-Athlon이다. 재디컴파일와 원문 변경은 없다.
`python -X utf8 tools/audit_language_sources.py`로 CD10.72와10.78 TAFF의 모든 언어 파일을 복호화해 실제 내용을 확인했다. CD의 느슨한 언어 파일과 EXE/DLL 리소스도 실행 없이 조사했다. 파일별 경로·Windows-1252 인코딩·바이트 수·SHA-256·섹션/키 수·실제 예시·PE 리소스는 [조사 JSON](language-source-audit-20261129.json)에 있다.

| 언어 | CD TAFF 파일 수 | 10.78 TAFF 파일 수 | 판정 |
| --- | ---: | ---: | --- |
| 영어 | 34 | 50 | 현행 10.78 표시 문구·명령·초기값을 기준으로 사용 |
| 한국어 | 0 | 0 | 기존 공통 번역 유지 |
| 일본어 | 0 | 0 | 기존 공통 번역 유지 |
| 독일어 | 39 | 39 | 실제 번역 있음. CD와10.78 차이를 기록하고 현행 대응 문구 우선 재사용 |
| 프랑스어 | 2 | 2 | config/xlat는 정상 번역이 아닌 시험 자료. 재사용 거부 |
| 스페인어 | 2 | 2 | config/xlat는 정상 번역이 아닌 시험 자료. 재사용 거부 |

프랑스어 `Loading → les`, `Please Wait → sépare les`, `Unrecoverable Exception! → Dieu appela!`, 스페인어 `Loading → los`, `Please Wait → que separe`, `Unrecoverable Exception! → Llamó Dios!`는 게임과 무관한 성서 문장 조각이다. 파일 존재를 번역 완료로 간주하지 않는다. CD의 독일어 설치 그림·인트로는 확인했으나 번역 확장을 위해 실행하거나 CD 복원을 재개하지 않는다. PE 설치 UI는 게임의 미션/도움말 번역을 채우지 못한다.

이번 조사 단위에서는 신규 직접 번역을 하지 않았다. 다음 단위에서는 독일어 표시 문구만 대응하고, 재사용할 수 없는 본문·11.01 추가 UI는 현행 영어 기준으로 보완한다. 게임 대본의 명령·초기값을 CD판으로 교체하지 않는다. dotnetpj 파일과 인계는 수정하지 않는다.

## 공통 자료와 cpppj 제품 연결(1393)

`assets/lang/{german,french,spanish}/`에 언어별 공식43본문·UI579키·11.01 UI·문장 캐시·출처 목록을 만들었다. 독일어는10.78의391개 동일 구조 구간과 UI492키를 우선 재사용했다(1394의 OK 교정 뒤491키). CD 자료와10.78 자료의 파일별 해시는 조사 JSON에 있으며, 재사용 구간/원천·새 번역/용어 교정 키 목록은 각 `provenance.json`에 있다. 프랑스어·스페인어의 시험 자료는 사용하지 않았다.

새 번역은 현행 영어의 표시 문장만 Google Translate로 처리하고 주요 메뉴·난이도·출력 모드 용어를 `european-overrides.json`에서 교정했다. `--translate` 개발 도구만 이 서비스에 접속하며 게임 실행에는 번역 서비스나 새 외부 접속을 추가하지 않았다. 사람의 문장 교정 완료를 뜻하지 않는다. 실행 명령·AI/기술/SP 초기값·진행 조건·치환자·그림·링크·서식 코드는 보호 원문과 독립 대조했다. 원본/CD 파일은 수정하지 않았다.

- 기존 번호(영어0/1·프랑스어2·독일어3·스페인어4·일본어5·한국어7)를 보존했다. 메뉴에서6개 언어를 선택하고 실제 설정 변경/저장·재실행에 연결했다.
- 공식 번들이 원본 TAFF의 유럽어 시험/구판 본문보다 우선한다. 사용자 맵·절대 경로·다른 디렉터리를 공식 번들로 오인하지 않으며 누락 본문은 기존 영어 대체를 사용한다. 한국어·일본어의 기존 정확 파일 우선순위는 유지한다.
- `IsExtendedLanguageNumber`는 한/일 외부 글꼴 판정으로 유지하고 `UsesBundledLanguage`로 번역표 사용 여부를 구별했다. 악센트·ß·œ·ñ·¿·¡는 원본 비트맵의 모든 사용 슬롯에서 실제 그림이 확인돼 그대로 사용한다. 새 글꼴을 EXE에 내장하거나 임의 시스템 글꼴로 바꾸지 않았다.
- 스커미시·Credits/About·Reset All·출력 모드·난이도·튜토리얼 조건 안내39키도 공통 자료를 사용한다. CP의 Reset All은 종료를, 웹은 모드 삭제/재로딩을 안내하며 기존 동작 명령은 보존한다.
- `package-cpppj.ps1`은 신규3개 언어의129본문·번역표·UI/출처138항목을 포함한다. 배포 검사기에도 필수 항목을 등록했다. 웹이 쓰는43개 stem과 번역은 같은 공통 자료에서 준비한다.

## 재생성·검사

```powershell
python -X utf8 tools/audit_language_sources.py
node webpj/tools/collect-european-ui.mjs
python -X utf8 tools/build_european_languages.py --write
python -X utf8 tools/audit_european_languages.py
npm --prefix webpj run prepare-assets
```

이미 확정한 문구는 공통 `phrases.json`에서 읽어 오프라인으로 재생성한다. 새로운 영어 문구가 추가된 경우에만 `build_european_languages.py --translate --write`로 누락 문구를 수집하고 용어/문장을 검토한다. 보호 원본 전체 추출이나 원본 실행은 필요 없다. 유럽어 원천 파일은 Git 자동 줄바꿈 변환을 억제해 공개 자산 SHA-256과 BOM을 유지한다.

## 검증 기록

공통 감사는129본문과 언어별579키의 원문 구조/표시 인코딩/출처 해시를 통과했다. 웹 집중31건·ESLint와 운영 번들 생성도 통과했다. cpppj 최초 관련564사례에서는 옛 미지원 언어 가정3사례/4단언이 실패했고, 실제 공통 번역을 기대하도록 고친 뒤 언어 관련81/81사례를 다시 통과했다(다른483사례도 통과). 원문 x86 fixture 기대값은 바꾸지 않았다.

실제 화면·전체 회귀·배포 최종 결과는 이 문서의 후속 검증 절에 기록한다. 자연 완주·실물 LAN/OS·물리 IME·모국어 문장 교정은 기존 사용자 확인 범위를 유지한다. dotnetpj 구현·검사·인계는 이 작업에서 변경하지 않는다.

### cpppj1393 최종 제품 결과

Release `NetstormCpp`·`NetstormRoot`와 관련 검사 빌드 종료0. 언어81/81·다른 관련483/483 사례가 통과했다. 새3언어×4:3/16:9/16:10의 메뉴·언어 선택·캠페인·Credits/About·Reset All·F1 도움말9회와 저장본 재실행3회가 모두 종료0이다. 마지막 바이너리 SHA-256은 `1791ab11fd08ce0067966a02d71c19fc84ae4cec7f7f1371f95009ad2af2c06f`다. 원본/CD·fixture·AGENTS의 2809파일 이름/내용 해시는 불변이다. [기계 판독 결과](../cpppj/language-expansion-1393-20261129.json).

[독일어6선택](screens/language-expansion-20261129/cpp-german-languages.png) · [프랑스어패치](screens/language-expansion-20261129/cpp-french-patch.png) · [스페인어도움말](screens/language-expansion-20261129/cpp-spanish-help.png). 원시는 Git 제외 `extracted/language-expansion/`와 `extracted/language-*.log`에 있다. 시작 인자는 저장된 선택으로 간주하지 않도록 실제 메뉴 선택으로 저장 검사를 고쳤으며 첫 실행기의 루프 라벨 재사용 오류도 교정했다. 제품의 저장 규칙이나 원문 fixture를 바꾸지 않았다.

## 배포1394 최종 결과

신규3언어의 일반 확인 단추 `OK`/`Ok`는 문맥 없는 형용사 번역 대신 표준 `OK`로 교정했다.129본문/579키 구조·출처 감사, 웹 관련41/41과 실제 F1 도움말3언어/세 화면비를 다시 통과했다. 독일어 도움말의 비활성 개발 메모 `[[ DO NOT TRANSLATE YET ]]`만 기존 영어 원문을 유지한다. 활성 도움말의 영어 대체를 번역 완료로 세지 않는다.

- 최종 ZIP: `extracted/cpp-languages-1394-final/NetstormReborn-11.01-cpppj.zip`, 206838226바이트·SHA-256 `fadf66402d805981b36a6415260a0afb80e37e51828e3d48d31b559493a3fc34`. 제품 EXE는1393 최종 빌드와 같은 `1791ab11fd08ce0067966a02d71c19fc84ae4cec7f7f1371f95009ad2af2c06f`다.
- 정적1618항목 전수·CRC·원천SHA·필수129본문/3표/UI/출처·외부글꼴/허가·BUILD_INFO·금지 상태 파일·실행파일 내 글꼴 부재 검사를 통과했다. 한글 경로 압축 해제1618파일/247396564바이트가 일치한다.
- 압축 해제본의 새3언어 실제 메뉴/F1·선택/저장3회와 같은 사용자 루트 재실행3회가 모두 종료0이다. `--help`·`--quickjs-selftest`도 각각 종료0이다. 실행 뒤 설치 폴더의1618파일/이름/내용은 ZIP과 같고 상태 파일은 분리 사용자 루트에만 생겼다. 보호 원본/CD·fixture·AGENTS는 불변이다.
- [배포 결과 JSON](../cpppj/language-package-1394-20261129.json) · [최종 스페인어 F1](screens/language-expansion-20261129/cpp-package-spanish-help.png). 처음 만든 `extracted/cpp-languages-1394/` ZIP은 OK 교정 전이므로 최종 배포로 사용하지 않는다.

CP-LANG-1~5의 AI 구현/제품·배포 검증 범위를 완료했다. 원본 전체 플레이/모국어 문장/물리 환경 검증은 기존 사용자 확인으로 남긴다. 마지막 디컴파일 PC는 HJOW-Athlon이며 재디컴파일은 하지 않았다.
