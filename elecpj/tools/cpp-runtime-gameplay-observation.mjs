// 같은 C++ 요청의 Gameplay 관측을 현재 JS 장기 owner와 원문 단위로 대조한다.
import {dumpCppGameplayGlobals} from './cpp-gameplay-globals.mjs';
import {dumpCppGameplayOwners} from './cpp-gameplay-owners.mjs';

// 관측하지 않은 이전 자료는 건너뛰고, 존재하는 두 원문의 모든 행과 바이트를 비교한다.
export function compareCppGameplayObservations(gameplay, client, label) {
    if (label !== 'begin' && label !== 'settled' && label !== 'reconnected') throw new RangeError('Gameplay 관측 시점 오류');
    const differences = []; // 차이를 덮거나 다른 시점의 값을 가져오지 않는다.
    // 관측한 각 형식을 같은 시점의 현재 값과 차례로 대조한다.
    for (const [name, dump] of [['gameplayGlobals', dumpCppGameplayGlobals], ['gameplayOwners', dumpCppGameplayOwners]]) {
        const observation = client[name]; // 이전 fixture의 null은 관측하지 않은 상태다.
        if (observation == null) continue;
        const expected = observation[label]?.text;
        if (typeof expected !== 'string') throw new TypeError('Gameplay 관측 원문 누락: ' + name);
        const actual = dump(gameplay); // 실제 현재 owner를 두 번 읽어 관측의 안정성을 확인한다.
        if (dump(gameplay) !== actual) throw new Error('Gameplay 반복 관측 변경: ' + name);
        if (actual !== expected) differences.push({name, expected, actual});
    }
    return differences;
}
