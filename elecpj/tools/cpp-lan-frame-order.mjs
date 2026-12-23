// 같은 실행의 실제 캡처 벽시계로 세 역할의 프레임 순서를 계산한다. 시각/난수/수신을 실행하지 않는다.

// 원시 IEEE754 비트의 절대 벽시계를 읽으며 음수/NaN/무한대를 순서 값으로 사용하지 않는다.
export function cppFrameWallSeconds(bits) {
    if (typeof bits !== 'string' || !/^(0|[1-9][0-9]*)$/u.test(bits) || BigInt(bits) > 0xffffffffffffffffn) throw new TypeError('C++ 캡처 벽시계 비트 형식 오류');
    const data = new DataView(new ArrayBuffer(8)); data.setBigUint64(0, BigInt(bits), true); const wall = data.getFloat64(0, true);
    if (!Number.isFinite(wall) || wall < 0) throw new RangeError('C++ 캡처 절대 벽시계 범위 오류'); return wall;
}

// 검증한 단일 실행에서 firstFrame부터 지정 역할/프레임의 캡처 시각까지 완성 프레임을 고른다.
// 같은 캡처 밀리초의 역할 순서는 owner 순서로만 고정한다. 아직 해당 시각에 시작하지 않은 역할은 작업0개다.
// 프레임 내부 패킷 도착 순서는 추정하지 않는다.
// endedRoles 에 든 역할은 전투 중 프로세스를 끝낸 기록이라 마지막의 네 경계가 덜 채워진 프레임을 뺀다(재접속의 원격). (2026-12-23 EL-9-85)
export function planCppLanFrameOrder(input, { firstFrame = 6, stopRole = 'remote', stopFrame = 72, endedRoles = [] } = {}) {
    if (!input?.clockTapeAvailable || !input.frameScheduleAvailable || input.clients?.map(client => client.role).join(',') !== 'host,peer,remote') throw new Error('C++ 같은 세 역할의 실제 시각/프레임 기록 필요');
    if (!Number.isSafeInteger(firstFrame) || firstFrame < 1 || !Number.isSafeInteger(stopFrame) || stopFrame < firstFrame || !['host', 'peer', 'remote'].includes(stopRole)) throw new RangeError('C++ 전역 캡처 선택 범위 오류');
    const source = input.clients.find(client => client.role === stopRole), stop = source.frameTable.rows.find(row => row.phase === 0 && row.frame === stopFrame);
    if (!stop) throw new Error('C++ 선택한 마지막 실제 캡처 누락'); const cutoff = cppFrameWallSeconds(stop.wallBits), jobs = [];
    for (const client of input.clients) { // 원래 역할별 순서와 네 경계를 보존하며 과거/미래 프레임을 섞지 않는다.
        const rows = client.frameTable.rows; if (!rows.some(row => row.phase === 0 && row.frame === firstFrame)) throw new Error('C++ 역할의 최초 실제 캡처 누락');
        let previousWall = null, expectedFrame = firstFrame; // 각 역할 자체의 연속성은 전역 정렬과 독립적으로 검사한다.
        for (let index = 0; index < rows.length; index++) { // 같은 원시 행에서0→2→1→다음0을 함께 빌린다.
            const capture = rows[index]; if (capture.phase !== 0) continue; const wall = cppFrameWallSeconds(capture.wallBits);
            if (previousWall !== null && wall < previousWall) throw new Error('C++ 절대 캡처 벽시계 역행'); previousWall = wall;
            if (capture.frame < firstFrame || wall > cutoff) continue;
            if (capture.frame !== expectedFrame++) throw new Error('C++ 전역 순서의 역할별 연속 캡처 누락');
            const beforeInput = rows[index + 1], afterFrame = rows[index + 2], nextCapture = rows[index + 3];
            if (!nextCapture && endedRoles.includes(client.role)) continue;
            if (beforeInput?.phase !== 2 || afterFrame?.phase !== 1 || nextCapture?.phase !== 0 || beforeInput.frame !== capture.frame || afterFrame.frame !== capture.frame || nextCapture.frame !== capture.frame + 1) throw new Error('C++ 선택 프레임의 실제 네 경계 누락');
            jobs.push({ role: client.role, owner: client.owner, frame: capture.frame, wall, capture: { ...capture }, beforeInput: { ...beforeInput }, afterFrame: { ...afterFrame }, nextCapture: { ...nextCapture } });
        }
    }
    jobs.sort((left, right) => left.wall - right.wall || left.owner - right.owner); return { cutoff, firstFrame, stopRole, stopFrame, jobs };
}
