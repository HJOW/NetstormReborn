// 제단 받침은 비활성일 때 HP 보유/최대HP가0이다. HP가 아닌 실제 등록과 건설 상태로 완성을 판정한다.
export function completedReplayDais(previous, current) {
    return current.objects.find(object => !previous.has(object.sid) && object.type === 165 && object.vtable === 0x00507950
        && !(object.state & 3) && !(object.flags & 9) && current.registered.includes(object.sid)) ?? null;
}
