# 원본 데이터 포맷 명세

3단계(원본 분석 — 데이터 포맷) 결과물. 도구는 모두 `tools/` 에 있고, 추출 결과는 `extracted/`(git 제외)에 만든다.

| 문서 | 대상 | 상태 | 도구 |
|---|---|---|---|
| [taff.md](taff.md) | `netstorm.tarc` 아카이브 | 완료 | `tools/taff.py` |
| [shp.md](shp.md) | `d/_shapes.shp` 스프라이트 | 완료 | `tools/shp.py` |
| [type.md](type.md) | `.type` 오브젝트 정의 | 문법 완료, 의미 일부 추정 | `tools/typefile.py` |
| [mission-script.md](mission-script.md) | 미션·메뉴 스크립트 | 문법 개요, 머리·섹션 조회 규칙 완료 | C# `MissionScript` |
| [xlat.md](xlat.md) | 원본 다국어 체계 | 포맷·해석 규칙 완료 | C# `XlatTable`, `GameLanguage` |
| [config.md](config.md) | `options.cfg`, `setup.cfg`, `!color.dat`, 팔레트, 설정 조회·치환 규칙 | 포맷·조회·치환 규칙 완료 | `tools/nscfg.py`, C# `ConfigText`, `ConfigStore` |
| [vfs.md](vfs.md) | 느슨한 파일 + 아카이브 조회 순서 | 정적 분석 완료 | C# `GameFileSystem` |
| [chfnt.md](chfnt.md) | 비트맵 글꼴 캐시 | 용도 확인 | — |
| [fort.md](fort.md) | `.fort` 요새/맵 | 컨테이너·오브젝트 레코드 완료 (일부 섹션 내부 미해석) | `tools/fort.py` |
| [nsmap.md](nsmap.md) | 커스텀 맵 `.nsmap`(11.01의 새 포맷)과 맵 만드는 방법 | 완료 | `tools/nsmap_check.py` |
| [hlp.md](hlp.md) | `help/*.HLP` WinHelp | 본문 토픽·그림 추출 완료, 탐색 정보 미검증 | `tools/hlp.py` + helpdeco |

기타:
* 실행 파일 리소스 추출: `tools/peres.py` (비트맵·문자열·다이얼로그·커서)
* 실행 파일 디컴파일: `tools/ghidra/run_decomp.ps1` → 패치판 `extracted/ghidra/`·`extracted/decomp/Netstorm.c`, CD판 `extracted/originalCD/ghidra/`·`extracted/originalCD/decomp/NETSTORM.c`. 모듈 맵 `tools/ghidra/module_map.py` → [../exe/modules.md](../exe/modules.md)
* 정밀 디컴파일(신뢰도 등급·패치판↔CD판 함수 대응): `tools/ghidra/refine_all.ps1` → `extracted/refined/` — [../exe/decompile-reliability.md](../exe/decompile-reliability.md)
* 원본 소스 파일 → C++ 빌드 경로 표: `tools/cpp_source_map.py` → [../../cpppj/SOURCE_MAP.md](../../cpppj/SOURCE_MAP.md). 디컴파일 결과에서 C++ 소스를 만드는 절차는 [../cpp-build.md](../cpp-build.md)
* 오디오(`sound/*.wav`, `music/*.mus`): 전부 표준 PCM WAV (별도 문서 없음)
* WinHelp 게임 규칙 요약: [../gameplay/help-manual.md](../gameplay/help-manual.md)

## 추출 순서 (처음 받은 사람용)

```powershell
python tools/taff.py extract originals/netstorm.tarc extracted/tarc
python tools/shp.py export
python tools/typefile.py json
python tools/peres.py originals/Netstorm.exe extracted/res/Netstorm
powershell -ExecutionPolicy Bypass -File tools/ghidra/run_decomp.ps1   # 약 10~20분
powershell -ExecutionPolicy Bypass -File tools/ghidra/run_decomp.ps1 -Edition originalCD   # 이전 CD판
# 정밀 디컴파일: 빠진 함수 복구 + 근거 기반 호출 규약 + 패치판↔CD판 함수 대응 + 신뢰도 등급 (두 판본, 약 20분)
# 결과: extracted/refined/originals/Netstorm.c, extracted/refined/originalCD/NETSTORM.c, extracted/refined/match.tsv
powershell -ExecutionPolicy Bypass -File tools/ghidra/refine_all.ps1
# 특정 주소만 따로 디컴파일할 때 (약 1분, 결과 extracted/decomp-at/)
powershell -ExecutionPolicy Bypass -File tools/ghidra/decompile_at.ps1 -Addresses 484ab0,4c2b20,4c3290
# Linux (PowerShell 없음, 약 5초): GHIDRA_DIR 을 생략하면 ~/Tools 의 최신 ghidra_* 를 쓴다
bash tools/ghidra/decompile_at.sh 484ab0 4c2b20 4c3290
```

디컴파일 결과와 Ghidra 프로젝트는 모두 `extracted/` 아래에 생성되어 Git에 커밋되지 않는다. 새로 분석할 때는 정밀 디컴파일(`extracted/refined/`)을 먼저 본다 — 함수마다 신뢰도 등급과 상대 판본의 짝이 붙어 있다 ([읽는 법](../exe/decompile-reliability.md)). 기본 디컴파일(`extracted/decomp/Netstorm.c`)은 기존 문서의 줄 번호 인용 때문에 그대로 둔다. 다른 PC에서 C 결과나 프로젝트가 필요하면 Ghidra와 JDK를 준비한 뒤 위 명령을 해당 PC에서 다시 실행해야 한다. 두 판본의 출력 경로는 분리되어 서로 덮어쓰지 않는다.

**기본 전체 디컴파일에는 빠진 함수가 있다(정밀 디컴파일에는 복구되어 있다).** Ghidra 자동 분석이 함수로 인식하지 못한 코드(직접 호출자가 없거나 가상 함수 표로만 호출되는 함수)는 `Netstorm.c`에 없다. 설정 키 문자열(`denySalvage` 등)이 검색되지 않으면 이 경우를 의심하고, 문자열 주소의 `push 주소` 참조를 바이트에서 찾아 `decompile_at.ps1`로 디컴파일한다 ([근거와 규모](../exe/mission-header-flags.md#7-ghidra-전체-디컴파일에서-빠진-함수-재현-방법-포함)).

WinHelp의 `helpdeco` 빌드와 추출 명령은 [hlp.md](hlp.md)의 재현 방법을 따른다.
