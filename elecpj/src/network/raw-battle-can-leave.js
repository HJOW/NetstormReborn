// CPP FinalizeBattleLeave의 4cbab0(0) 관문이다. loggedIn>=2 조건을 덧붙이지 않는다.
// 조회는 선택된 위치에서만 실행하며 사제 재조회·신전 보유 단락·팀/flag(0) 순서를 유지한다.
export function canLeaveBattle(hooks) {
    if (!hooks.findPriest(hooks.localOwner())) return false;
    if (!hooks.temple(hooks.localOwner())) {
        const funds = hooks.playerKnown() ? hooks.funds(hooks.localOwner()) : 0;
        if (funds < hooks.templeCost()) return false;
        const priest = hooks.findPriest(hooks.localOwner());
        if (priest > 65535) throw new RangeError('Leave의 현재 사제 SID 폭');
        if (hooks.groundImmobile(priest)) return false;
    }
    return !hooks.teamFinished() && !hooks.flagFinished(0);
}
