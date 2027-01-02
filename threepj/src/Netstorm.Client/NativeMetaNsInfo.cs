using Netstorm.Client.Gump;

// 원문 메타 표시의 같은 현재 NSInfo 등록을 다시 부착한다.
namespace Netstorm.Client;

/// <summary>0047cab0의 현재 NSInfo 표시 갱신이다.</summary>
public static class NativeMetaNsInfo
{
    /// <summary>비어 있지 않은 현재 노드를 분리한 뒤 공유 슬롯과 좌표를 다시 읽어 표시한다.</summary>
    public static void Refresh(ClientNsInfoGlobals globals, NativeMetaParticipantHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        if (globals.Current.Value == 0) return;
        (hooks.Push ?? throw new InvalidOperationException("메타 NSInfo의 실제 Push 미연결"))(globals.Current.Value);
        uint current = globals.Current.Value;
        GumpCreateNode node = (hooks.Gump ?? throw new InvalidOperationException("메타 NSInfo의 실제 Gump 조회 미연결"))(current);
        node.Flags |= 1;
        (hooks.Attach ?? throw new InvalidOperationException("메타 NSInfo의 실제 Attach 미연결"))(current, node.X, node.Y, 0, 0);
    }
}
