using Netstorm.Client.Gump;

// 메타 구역 설명과 번호의 현재 Gump 재사용 및 부착을 제공한다.
namespace Netstorm.Client;

/// <summary>메타 구역 이름표가 실제로 선택한 문자·Gump 장치다.</summary>
public sealed class NativeMetaSceneLabelHooks
{
    /// <summary>새 TextGump를 할당한다.</summary>
    public Func<uint>? CreateText { get; init; }
    /// <summary>등록된 일련번호로 현재 노드를 찾는다.</summary>
    public Func<uint, uint>? FindSerial { get; init; }
    /// <summary>복귀 가능한 원본 진단을 전달한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
    /// <summary>기존 노드를 부모에서 분리한다.</summary>
    public Action<uint>? Push { get; init; }
    /// <summary>기존 문자 조각을 비운다.</summary>
    public Action<uint>? ClearText { get; init; }
    /// <summary>문자에 맞춰 노드 크기를 조정한다.</summary>
    public Action<uint, int, int>? FitText { get; init; }
    /// <summary>현재 실제 노드를 조회한다.</summary>
    public Func<uint, GumpCreateNode>? Gump { get; init; }
    /// <summary>노드와 객체를 서로 참조하도록 연결한다.</summary>
    public Action<uint, uint>? Reference { get; init; }
    /// <summary>현재 부모에 노드를 붙인다.</summary>
    public Action<uint, float, float, uint, uint>? Attach { get; init; }
}

/// <summary>메타 장면의 세 구역 이름표에 공통인 생성·재사용·부착이다.</summary>
public static class NativeMetaSceneLabel
{
    /// <summary>실제로 도달한 하위 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 구역 이름표의 실제 장치 미연결");

    /// <summary>기존 일련번호가 없으면 생성하고 있으면 조회·분리·문자 비우기를 수행한다.</summary>
    public static uint Select(uint serial, string expression, uint line, NativeMetaSceneLabelHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (serial == 0) return Need(hooks.CreateText)();
        uint token = Need(hooks.FindSerial)(serial);
        if (token == 0) Need(hooks.Assertion)(expression, ".\\Metadisplay.cpp", line);
        Need(hooks.Push)(token);
        Need(hooks.ClearText)(token);
        return token;
    }

    /// <summary>문자 크기 조정과 객체 참조 뒤 현재 크기·부모로 부착하고 깊이를 기록한다.</summary>
    public static void Attach(uint token, uint sid, bool centered, Func<uint> parent, NativeMetaSceneLabelHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        Need(hooks.FitText)(token, 0, 0);
        GumpCreateNode node = Need(hooks.Gump)(token);
        node.Flags |= 0x20000u;
        Need(hooks.Reference)(token, sid);
        float x = (float)((double)node.BaseWidth * -0.5);
        float y = centered ? (float)((double)node.BaseHeight * -0.5) : 10.0f;
        Need(hooks.Attach)(token, x, y, parent(), 0);
        node.Depth = 19;
    }
}
