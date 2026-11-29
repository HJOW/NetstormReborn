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
