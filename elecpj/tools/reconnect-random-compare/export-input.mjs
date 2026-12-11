// 고정 재접속 난수 기록을 C++ 비교 도구가 읽는 UTF-8 텍스트로 표준 출력에 쓴다.
import { readFileSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';

const trace = JSON.parse(gunzipSync(readFileSync(new URL('../../tests/fixtures/reconnect-random-e1986.json.gz', import.meta.url))).toString('utf8')); // 실제 캡처한 초기·최종 상태와 호출 순서다.
const lines = [`${trace.initial} ${trace.final}`]; // C++ 도구의 첫 줄은 초기 상태와 최종 상태다.
for (const [limit, value, state] of trace.calls) lines.push(`${limit} ${value} ${state}`); // 실제 순서를 바꾸지 않고 각 호출을 한 줄로 옮긴다.
process.stdout.write(`${lines.join('\n')}\n`);
