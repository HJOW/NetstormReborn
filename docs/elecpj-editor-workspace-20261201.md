# Edit 이관 장부·작업 namespace — WB04-E1528

EL-8a2b의 `main/editor-catalog-workspace.js`를 구현했다. 선행은 E1526 파일 장치(`a85e82675`)와 E1527 목록/메타(`2aaf37445`)다. cpppj `client/EditorMapCatalogFiles.cpp`의 마지막 변경 `68a9545e25b148e5d4910fe532c9ec4009be8702`와 관련11개 C++ 시험의 계약을 읽었다. 실제 메뉴·IPC 조립은 EL-8a3에 남으며 편집 세션/저장은 후속 EL-8b·c다.

## 이관 계약

생성은 source/work/metadata의 실제 경계를 확정할 뿐 디렉터리를 만들지 않는다. 최초 사용 시 설치 loose 입력을 사용자 작업본에 한 번 복사한다. 결과 목록은 source와 work를 합성한 순서가 아니라 실제 work OS 열거 순서다. 기존 사용자 수정·신규 파일·물리 이름 전체·대소문자 별칭을 보존한다. Linux/macOS의 물리 이름도 원본 ASCII 대소문자 규칙으로 대응하고, 같은 별칭의 두 파일은 임의 선택하지 않는다.

- **Pending1:** 명시 복사는 복사 전 durable로 기록한다. Pending에 작업본이 있으면 완료로 복구한다. 작업본이 없으면 명시 오류이며 원본을 자동 재복사하지 않는다.
- **Completed2:** 완료 뒤 작업본 부재는 삭제 표식이다. 재시작·원본 경로/대소문자 별칭·직접 prepare에도 원본/아카이브로 되살리지 않는다.
- **목록 배치:** 수백 파일 이관은 메모리 장부를 누적하고 마지막에 한 번 durable 게시한다. 중간 복사 실패도 Pending을 게시한 뒤 원래 오류를 전달한다. 장부 게시 실패 owner는 이후 성공할 수 없도록 중단한다.
- **archive-only:** 일반 읽기는 가상 내용만 반환하고 loose 목록/장부에 추가하지 않는다. 직접 편집의 prepare만 작업본에 설치한다. 완료 삭제는 archive fallback도 막는다.

장부는 사용자 metadata 루트의 **electron-catalog-v1.json**이며 엄격한 UTF-8·버전·source/work identity·경로·단계·중복 키를 검사한다. 기존 C++ `catalog-v1.dat`를 덮지 않는 Electron 전용 내부 장부다. 두 판이 공유하는 fort/시나리오 파일 형식은 그대로다. 다른 root의 장부와 손상·권한 오류를 빈 장부로 바꾸지 않는다.

**electron-catalog.lock**은 Node owner끼리 배타 생성하는 lease다. 실제 PID 생존과 토큰을 검사해 종료된 owner의 같은 낡은 lease만 회수하고, dispose는 자기 토큰만 지운다. C++의 별도 장부/잠금과 상호 운용하는 잠금이라고 주장하지 않는다. 메타데이터/임시 파일도 사용자 루트 밖에 생성하지 않도록 호출자가 검증한 루트를 제공한다.

파일 장치의 최초 복사는 `COPYFILE_EXCL`로 보완했다. 바이트뿐 아니라 설치 원본의 실제 readonly 속성도 유지하고 기존 사용자 작업본은 덮지 않는다. Template 저장의 권한/이름 관문은 EL-8b·c에서 연결한다.

## 검증

임시 디스크·독립 장부 입력으로 다음을 확인했다. 실제 originals/사용자 저장은 수정하지 않았다.

1. source127개와 기존 사용자 파일·신규 저장의 실제 work 순서, 한글/공백 경로, 현재 파일 재읽기.
2. 완료 삭제의 재시작·대소문자/source 절대 경로/prepare/열거에서 부활 방지와 원본 보존.
3. 실제 readonly 속성의 최초 복사/기존 작업본 보존.
4. Pending 있음 복구·Pending missing 명시 오류, 손상/다른 root/경로 이탈/알 수 없는 단계/중복 장부 보존.
5. 장부 rename/읽기 권한 실패의 원인·기존 삭제 표식 보존과 실패 owner 중단.
6. archive-only 목록 비포함·직접 설치·완료 삭제 뒤 fallback 차단.
7. 별도 Node 자식 프로세스의 동시 lease 거부, 낡은 lease 회수와 다른 토큰 보존.
8. 목록 배치의 실제 copy 실패를 주입해 durable Pending과 다음 owner의 재복사 거부 확인.

최초 lint의 caught-error 원인 보존3곳과 finally의 throw는 원인 연결·반납 뒤 오류 전파로 교정했다. 집중 첫8개 통과, Electron 첫 전체82/82·lint 통과 뒤 배치 실패 검사를 추가해 최종 **83/83**(18.29초)을 통과했다. 대응표210행·경계59파일/직접오류29곳도 통과했다.

정기 **Node22.23.5 전체7,092/7,092**(891.34초, 실패/취소/미실행0, 벽시계891.61초)을 통과했다. 런타임은 Git 제외 `extracted/webpj-node22/node_modules/node-win-x64/bin/node.exe`를 사용하고 해당 실행의 PATH를 같은 디렉터리로 우선했다. 웹 제품 소스/번들은 이 단위에서 변경하지 않았다. 산출물은 Git 제외 `elecpj/out/e1528-{electron-tests,electron-final,node22-full}.log`와 `e1528-node22-time.json`이다. 실제 게임 창은 띄우지 않았다.
