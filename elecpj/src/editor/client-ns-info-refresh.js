// 현재 Client NSInfo를 원문의 Push 뒤 재조회·표시·재부착 순서로 갱신한다.
export function refreshClientNsInfo(app) {
    const globals=app?._clientNsInfo,root=app?._clientGump;
    if(!globals||!root||!app?._campaignProduction?.ui)throw new Error('메타 수신의 현재 NSInfo UI 없음');
    if(!globals.current)return;
    root.tree().push(globals.current);
    const token=globals.current,node=root.node(token);
    if(!node)throw new Error('메타 수신의 현재 NSInfo 노드 없음');
    node.flags=(node.flags|1)>>>0;
    root.attach(token,node.x,node.y,0,0);
}
