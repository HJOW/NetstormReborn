// 실제 두 창의 생산 재계산 관측을 C++ Factory 관측기에 전달한다.
import fs from 'node:fs';

// 사용자가 지정한 실제 결과 파일별 세 건설·생산 시점을 순서대로 보존한다.
for (const [index, filename] of process.argv.slice(2).entries()) {
    // 결과 파일을 읽은 실제 LAN 창 검사 보고이다.
    const report = JSON.parse(fs.readFileSync(filename, 'utf8'));
    if (!report.ok) throw new Error('실제 LAN 창 검사 실패');
    // 보고 단계에서 생산 재계산 입력 행만 고른 목록이며 3행이어야 한다.
    const rows = report.stages.filter(value => value.name === 'production-refresh-input');
    if (rows.length !== 3) throw new Error('실제 Factory 생산 관측 수 오류');
    // 각 현재 Factory와 종속 50바이트 및 허용 상태만 입력한다.
    for (const row of rows) {
        if (row.fort || !row.battle || row.fullDeck !== 0 || row.config !== 0 || !Array.isArray(row.allowed) || !row.factories.length) throw new Error('실제 Factory 관측 형식 오류');
        // C++ 관측기에 넘길 표본 이름, 단계, 주인, 설정, Factory 수 필드이다.
        const fields = [`sample${index + 1}`, row.stage, row.owner, row.config, row.fullDeck, row.before, row.factories.length];
        // 실제 목록 순서와 종속 순서를 C++에 넘긴다.
        for (const factory of row.factories) {
            fields.push(factory.sid, factory.raw, factory.type.flags1, factory.type.flags2, factory.contents.length);
            for (const child of factory.contents) fields.push(child.sid, child.raw); // 각 같은 SID와 원시 슬롯이다.
        }
        fields.push(row.allowed.length); for (const value of row.allowed) fields.push(value.type, Number(value.value)); // 실제 허용 조회다.
        console.log(fields.join('\t'));
    }
}
