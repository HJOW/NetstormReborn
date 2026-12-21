# 1522 — 벌프 Drop의 원격 SP 증가 수정

HJOW-Athlon, 2026-12-21. 마지막 디컴파일 PC도 HJOW-Athlon이다. 기존 정밀 원문을 읽었으며 재디컴파일·원문 변경은 없다. [1521 재현](cpp-lan-carrier-1521-20261221.md)의 원격 SP 증가를 수정했다. 실제 두 Client의 채집→Drop→Pickup→Drop에서 양쪽 SP1600을 유지하고 같은 내용물/바닥 결정을 확인했다. CP-MPBUG-3의 선행 판정을 마친다.

## 원인과 원본 대조

10.78 `00427070`은 kind genus의 `0x8000`이 켜진 운반물의 +22를1로 표시하고, 요청0x50의 마지막 BYTE에 그 값을 보낸다. `00444bc0`은 바닥 배치에 성공하면 그 값을 서버 내용물 +22에 저장한 뒤 삭제한다. `004aeeb0`은 살아 있는 부모의 nugget 내용물을 삭제할 때 +22가0이면 지갑·SP를 가산한다. 따라서 서버의 Drop은 지급하지 않는다.

그러나 `004ac340`의0x2e 삭제 패킷은8바이트의 SID/상위 flags/최근 표식만 담는다. `00433170`도 +22를 복원하지 않는다. 내용물0x2d의 `004aeb40` writer·`004327b0` receiver는 +23/+24를 전달하지만 +22는 전달하지 않는다. 원격 내용물의 +22가0인 채 삭제 전처리에 도달해 소유자1 SP에200이 잘못 더해진다. 서버의 정상 결과와 비교한 실제1521 재현에서 첫 Drop 뒤1600/1800, 두 번째 뒤1600/2000이었다. 이를 원래 NB17의 “Drop 미반영”과 같은 증상이라고 부르지는 않는다.

## 수정 범위와 통신 계약

새 `client/ContentDeletionReplication.h`를 실제 Native Client 연결부에만 적용했다. 원본 `RawCarrierDrop`, `RawFormPacket`, `RawSquidMutationReceive`, `ContentFormLifetime`의 순수 몸체와 기존 PE fixture는 그대로다.

- 서버의 내용물 preDestroy 뒤 아직 반납되지 않은 실제 Content VT `0x512208`의 +22를 읽는다. 비영이면 삭제 flags의 **`0x40000000`**을 추가한다. 장기 Storage의 기본 Form 삭제와 Session World 삭제 두 방송 경로에 적용한다.
- 원래0x2e의 상위 flags WORD에서 **`0x4000`**으로 전달된다. 메시지/버전/길이8·SID/기존 flags·최근 표식은 유지한다. 원문의 최근 표식 작성 `004add10`은 피해 소유자 번호를 기록하므로 이 상위 비트와 겹치지 않는다. 원본 writer의 임의 입력을 정규화하거나 token 마스크를 바꾸지 않는다.
- Native 수신 어댑터는 실제 가상 삭제 직전에 이 비트가 있는 같은 PATCH Content의 +22를1로 복원한다. 이후 원래 수명·Unpop·반납을 실행한다. 표식이 없는 정상 반납의200SP 지급과 dead 부모의 무지급은 유지한다. 다른 클래스의 같은 위치·CD판에는 적용하지 않는다.

이는 **11.01의 삭제 플래그 의미 확장**이다. 구형10.78 Client는 비트를 무시하므로 이 수정의 SP 일치를 보장하지 않는다. 10.78과의 실제 상호 접속 시험은 수행하지 않았다. DN과의 통신 호환을 위해 같은 의미를 이식해야 하며, EL은 자기 통신 방식에서도 억제 값이 삭제 전에 보존돼야 한다. 저장/Fort/english 형식은 바꾸지 않았다.

## 집중 검사

Release NetstormCpp·NetstormRoot·netstorm_construction_owner_tests 빌드 종료0. 내용물 관련7사례 및 해당 집중 대상 전체 **659사례·실패체크0·종료0**이다. 전체 CTest는 반복하지 않았다.

새 통합 검사는 독립 서버/원격 Pool을 실제 공장·내용물 부착·공통 삭제·원래8바이트 writer·원래 삭제 receiver·내용물 수명으로 연결한다. 지급 억제0/1 × 부모 생존/죽음 × 현지/다른 소유자8조합에서 양쪽 SP, 정상 반납200지급, 지갑/소리, 실제 반납·종속 링크와 최근 표식5의 보존을 확인한다. 다른 클래스/CD 비적용 검사도 추가했다. 기존 PE 기반 검사는 수정하지 않았다.

첫 새 검사에서는 dead 부모의 head가0이 된다고 잘못 기대해4체크가 실패했다. `RawSquidContainedUnpop::Detach`는 부모 dead일 때 링크를 보존하고 부모 삭제 루프가 마무리한다. 그 원본 계약에 맞춰 새 검사만 교정했으며 최초 실패 로그를 원시에 남겼다. SP 검사나 기존 fixture를 약화하지 않았다.

## 실제 TCP 실행

1521의 동일 도구·엄격한 SP 보존 단언을 그대로 사용했다.

```powershell
python -X utf8 tools/cpp_lan_carrier_probe.py --output extracted/cpp-lan-carrier-1522/tcp --port 25780
```

격리 Fort의 실제 GetTechnology135/77, 실제 두 참가자 로그인·송금, Thunder Temple/Workshop·제네레이터/벌프의 정상 생산, 실제 공급/배치 허용 검사를 거쳤다. 선택한 간헐천은SID15023(145,217), 무료 다리11개를 실제 배치해 연결했다. CreateAt·가짜 내용물/그래프/승인 주입·사제 포획·특정 적 공격은 없다.

| 관측 | 양쪽 결과 | 호스트/원격 owner1 SP |
| --- | --- | --- |
| 채집 | 벌프SID15263, Form15311·kind154·mask32·argument0 | 1600 / 1600 |
| 첫 Drop | 빈 내용물·같은 바닥 결정 | 1600 / 1600 |
| 실제 Pickup0x4f | 같은 Form15314·kind154·mask32·argument0, 이전 바닥 SID 제거 | 1600 / 1600 |
| 두 번째 Drop | 빈 내용물·같은 바닥 SID15315(144,218) | 1600 / 1600 |

owner2 SP도 양쪽4500을 유지했다. 호스트 역할1/1·원격0/0, 도구 passed:true·종료0, 두 Client 정상 종료0이다. NB16/17의 원격 반영 누락은 이 로컬 TCP 조건에서 현행 미재현이며, 별도 발견한 Drop SP 불일치는 수정·재검증했다. 실물 두 PC LAN·자연 기술 획득·다른 운반물·교전 전체를 이 실행으로 확인했다고 주장하지 않는다.

## 자료와 후속

[결과 JSON](cpp-lan-carrier-1522-20261221-results.json)·로컬 텍스트 원시 압축: `extracted/evidence/cpppj/cpp-lan-carrier-1522-20261221-evidence.zip`에 빌드·최초/교정 검사·전체 집중659·실제 요청/TSV/로그를 보존했다. 2026-12-21 사용자 요청에 따라 이미지는 Git 근거 자료에서 제외하고 로컬 extracted에만 유지한다. EXE/압축 SHA-256·항목 수는 JSON에 있다. 보호2,817파일과 실제 사용자 저장 폴더(파일0·빈 Server/logs)도1514 장부와 같다. 모든 실제 실행은 `extracted/` 아래 별도 NETSTORM_USER_DATA를 사용하고 소유 프로세스만 종료했다.

DN `RawContentLifetime`·`RawSurfaceStorage.Process`/`RawSurfaceWorld.TransmitDeletion` 및 WB/EL의 공통 `content-form-lifetime.js`·`raw-surface-storage.js`/`raw-surface-world.js`는 같은 +22/삭제 경로를 갖고 아직 이 수정이 없다. DN-CP1522-1과 EL-10-05에 후속을 등록한다. 웹 자체는 MP가 없으므로 공유 코드의 비멀티 동작/검사 보존을 포함한다. EL-10-04/05의 CPP 선행 판정은 해소하되 각 판본 실제 검증은 남는다. 다음 CPP 단위는 CP-MPBUG-4의 실제 Fort 적재 전 호스트 상실 조건을 이어 간다.

**1523 보관 위치 변경(2026-12-21 사용자 요청).** 비교 원시 압축파일은 위 `extracted/evidence/cpppj/`로 바이트 변경 없이 이동했으며 Git 추적에서 제외했다. 본 설명과 결과 JSON만 커밋한다. 압축 안의 기존 이미지·로그는 로컬에 그대로 보존하고, 새 체크아웃에는 포함되지 않는다. SHA-256·크기·로컬 경로는 결과 JSON의 `evidence`에 있다.
