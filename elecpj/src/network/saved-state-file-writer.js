// 원문 File의 mode2/create1·이름 고리와 고정 사용자 저장 장치의 동기 대여를 연결한다.
// 반환 hooks는 같은 Front가 값형으로 보유하며 생성만으로 파일/경로/고리를 조회하지 않는다.
// selection = { observer, guard } — 둘 다 없으면 기존 열기 그대로 실행한다. observer가 있으면 시작/끝의 동기 값 관찰·이미지·성공 판정을 묶고, guard가 있으면 실제 FILE 생성 전에 허용을 묻는다. guard 거절은 ObserveSavedStateWrite에서만 정상 취소로 소비한다. (2026-12-06 WB04-E1781, 2026-12-09 WB04-E1858)
import {SavedStateGuardCancelled} from '../../../webpj/www/core/raw-saved-state-write.js'; // guard 취소의 같은 제품 인계점이다. (2026-12-09 WB04-E1858)

// 관찰 사본의 경로 할당 실패는 원문 파일 작업을 중단시키지 않는다.
function keepHealthy(report, body) { try { body(); } catch { report.captureHealthy = false; } }
// 같은 시도 관찰 결과의 읽기 전용 사본을 관찰자에게 넘긴다.
function snapshot(report) { return { ...report, image: report.image.slice() }; }
// 실제 FILE과 관찰 사본은 같은 서비스 수명이며 외부 observer가 FILE을 소유하지 않는다. (CPP SavedStateWriterFile의 관찰 부분)
function makeWriteObservation(observer) {
    let nextAttempt = 0, attemptDepth = 0, observing = false;
    const report = { attempt: 0, opened: false, closed: false, allWritesComplete: true, streamError: false, closeResult: 0, requestedBytes: 0, image: [], captureHealthy: true, observerHealthy: true, finished: false, normalReturn: false, success: false };
    // callback은 현재 값만 빌린다. 시작 실패도 최종 성공 조건에서 제외한다.
    const notify = () => { try { observer(snapshot(report)); } catch { report.observerHealthy = false; report.success = false; } };
    return {
        // 실제 원문 관문보다 앞에서 세대 무효화를 통지하되 파일/이름 고리를 열지 않는다.
        begin() {
            if (attemptDepth) { attemptDepth += 1; report.captureHealthy = false; report.observerHealthy = false; report.success = false; return; } // 중첩 본문의 I/O는 같은 실패 관찰에 누적하고 새 성공 사건을 만들지 않는다.
            attemptDepth = 1;
            report.attempt = (nextAttempt += 1); report.opened = false; report.closed = false; report.allWritesComplete = true; report.streamError = false; report.closeResult = 0; report.requestedBytes = 0; report.image = []; report.captureHealthy = true; report.observerHealthy = true; report.finished = false; report.normalReturn = false; report.success = false;
            observing = true; notify();
        },
        opened() { if (observing) report.opened = true; },
        // 실제 fwrite에 넘길 바이트만 순서대로 복제한다. 실패 뒤 부분 디스크 내용이라고 주장하지 않는다.
        request(bytes) {
            if (!observing) return;
            const total = bytes.length;
            if (total > Number.MAX_SAFE_INTEGER - report.requestedBytes) { report.captureHealthy = false; return; }
            report.requestedBytes += total;
            // 기록하려는 바이트를 관측 이미지에 덧붙인다.
            keepHealthy(report, () => { for (const byte of bytes) report.image.push(byte); });
        },
        wrote(bytes, written) { if (observing) report.allWritesComplete = report.allWritesComplete && written === bytes.length; },
        // FILE이 닫히기 전에만 오류를 조회하며 관찰 장치의 예외는 실패 상태로 흡수한다.
        recordError(get) {
            if (!observing) return;
            try { if (get()) report.streamError = true; } catch { report.captureHealthy = false; }
        },
        closed(result) { if (observing) { report.closed = true; report.closeResult = result; } },
        // 원문 정상 꼬리와 부분 예외를 구별하고 전체976BYTE/모든 실제 쓰기 성공만 게시한다.
        end(normal) {
            if (attemptDepth > 1) { attemptDepth -= 1; report.captureHealthy = false; report.observerHealthy = false; report.success = false; return; } // 내부 종료가 외부의 관측을 끄거나 내부 image로 외부 성공을 게시하지 못하게 한다.
            if (!attemptDepth) return;
            report.finished = true; report.normalReturn = normal;
            report.success = normal && report.opened && report.closed && report.allWritesComplete && !report.streamError
                && report.closeResult === 0 && report.requestedBytes === 976 && report.image.length === 976 && report.captureHealthy && report.observerHealthy;
            notify(); attemptDepth = 0; observing = false;
        },
    };
}
// 저장 상태 파일을 쓰는 훅들을 만든다.
export function makeSavedStateFileWriteHooks(fileNames, device, currentFort, selection = {}) {
    let token = null; // 현재 실제 writer 대여이며 OS descriptor는 메인 밖으로 전달되지 않는다.
    const observer = selection?.observer ?? null;
    if (observer !== null && typeof observer !== 'function') throw new TypeError('저장 상태 관찰자 계약 위반');
    const guard = selection?.guard ?? null;
    if (guard !== null && typeof guard !== 'function') throw new TypeError('저장 상태 guard 계약 위반');
    const watch = observer ? makeWriteObservation(observer) : null; // 선택 관찰이 없으면 사본/추가 CRT 조회도 수행하지 않는다.
    // 경로 고리와 VFS 정책은 실제 open 위치에서 수행하고 이름/FILE을 미리 캐시하지 않는다.
    // Linux·맥의 절대 경로('/'로 시작)도 완성된 이름이므로 앞에 '.\'를 붙이지 않는다. (2026-12-28 E3041)
    const resolveSpec = () => { fileNames.format([{ kind: -2, text: '' }, { kind: -2, text: 'd' }, { kind: -3, text: '!state.dat' }]); const name = device.path().split('\0')[0]; return /^\/|[\\:]/u.test(name) ? name : '.\\' + name; };
    return {
        // 확인용/쓰기용 이름 조회는 각각 원문 writer가 선택한 시점에 실행한다.
        currentFort,
        ...(watch ? { observationBegin: () => watch.begin(), observationEnd: (normal) => watch.end(normal) } : {}),
        // CPP SavedStateFilePath와 FileSpec Device의 두 고리 칸을 실제 열기 위치에서 소비한다.
        open: (mode, create) => {
            if (token !== null) throw new Error('저장 상태 writer의 이전 File 대여 미반납');
            if (mode !== 2 || create !== 1) throw new Error('저장 상태 writer의 실제 열기 모드 계약');
            const spec = resolveSpec();
            if (guard && !guard(spec)) throw new SavedStateGuardCancelled(); // 실제 FILE 생성/절삭 전에만 이 전용 취소가 발생한다. 정책의 파일/진단 효과는 Native 오류 상태를 덮지 않는다(JS에는 CRT/Win32 TLS가 없다).
            fileNames.device(spec.replace(/\//gu, '\\')); token = device.openWrite();
            if (watch) watch.opened();
        },
        // 순차 Native 쓰기만 전달하고 부분 반환값으로 본문 예외/재시도를 추가하지 않는다.
        write: (bytes, offset) => {
            if (token === null || offset !== -1) throw new Error('저장 상태 writer의 현재 순차 File 계약');
            if (watch) watch.request(bytes);
            const written = device.write(token, bytes);
            if (watch) { watch.wrote(bytes, written); watch.recordError(() => device.error(token)); }
            return written;
        },
        // 같은 현재 FILE의 ferror 대응값은 명시 관찰자가 요청할 때만 조회한다.
        error: () => { if (token === null) throw new Error('저장 상태 writer의 현재 File 오류 조회 계약'); return device.error(token); },
        // 메인 close 실패에서도 같은 토큰을 다시 닫지 않는다. 정상/예외 부모가 호출 위치를 소유한다.
        close: () => {
            if (token === null) throw new Error('저장 상태 writer의 현재 File 반납 계약'); const current = token; token = null;
            if (watch) watch.recordError(() => device.error(current));
            const result = device.close(current);
            if (watch) watch.closed(result);
            return result;
        },
    };
}
