using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Chat;

// 참가자 입장 알림을 현재 monitor 설정과 일반 Chat 제출에 연결한다.
namespace Netstorm.Client;

/// <summary>원본 알림이 선택한 포커스·설정·Chat 장치다.</summary>
public sealed class ClientMetaParticipantMonitorHooks
{
    /// <summary>게임 창이 현재 포커스를 가졌는지 조회한다.</summary>
    public Func<bool>? Focused { get; init; }
    /// <summary>현재 게임 창에 포커스를 돌린다.</summary>
    public Action? Focus { get; init; }
    /// <summary>현재 자신의 실제 NUL 종료 Handle을 빌린다.</summary>
    public Func<ReadOnlyMemory<byte>>? Handle { get; init; }
    /// <summary>현재 monitorMessage 설정을 읽는다.</summary>
    public Func<string>? Message { get; init; }
    /// <summary>현재 monitorFormat 설정을 읽는다.</summary>
    public Func<string>? Format { get; init; }
    /// <summary>현재 일반 Chat 경로에 서식과 줄을 제출한다.</summary>
    public Action<string, string>? Submit { get; init; }
}

/// <summary>포커스 관문과 참가자 이름 모니터 문구의 원본 순서를 수행한다.</summary>
public static class ClientMetaParticipantMonitor
{
    /// <summary>선택된 위치에서만 실제 장치를 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("참가자 monitor의 실제 장치 미연결");

    /// <summary>현재 실제 BYTE의 첫 NUL까지만 읽는다.</summary>
    private static string Text(ReadOnlySpan<byte> value)
    {
        int end = value.IndexOf((byte)0);
        if (end < 0) throw new ArgumentOutOfRangeException(nameof(value), "입장 모니터 이름의 실제 NUL 물리 부족");
        return Encoding.Latin1.GetString(value[..end]);
    }

    /// <summary>C 로캘의 ASCII 영문만 접어 두 실제 BYTE 이름을 비교한다.</summary>
    private static bool EqualName(string left, string right)
    {
        if (left.Length != right.Length) return false;
        // 첫 다른 BYTE에서 비교를 끝내며 비ASCII BYTE는 그대로 둔다.
        for (int index = 0; index < left.Length; index++)
        {
            char a = left[index], b = right[index];
            if (a is >= 'A' and <= 'Z') a = (char)(a + 32);
            if (b is >= 'A' and <= 'Z') b = (char)(b + 32);
            if (a != b) return false;
        }
        return true;
    }

    /// <summary>알림 포커스 후 monitor가 켜진 경우 현재 설정과 이름으로 256바이트 Chat 줄을 제출한다.</summary>
    public static void Notify(MonitorTimeState state, ReadOnlyMemory<byte> name, ClientMetaParticipantMonitorHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (state.Alert != 0 && !Need(hooks.Focused)()) Need(hooks.Focus)();
        if (state.Monitor == 0) return;
        string own = Text(Need(hooks.Handle)().Span); bool mine = EqualName(Text(name.Span), own);
        byte[] encoded = OriginalText.EncodeWindows1252(Need(hooks.Message)());
        int end = Array.IndexOf(encoded, (byte)0); if (end < 0) end = encoded.Length;
        string message = Encoding.Latin1.GetString(encoded, 0, end);
        string line = (mine ? "EVERYONE" : Text(name.Span)) + ": " + message + "\n";
        if (line.Length >= 256) throw new ArgumentOutOfRangeException(nameof(name), "입장 모니터의 원문256BYTE 서식 범위");
        string format = Encoding.Latin1.GetString(OriginalText.EncodeWindows1252(Need(hooks.Format)()));
        Need(hooks.Submit)(format, line);
    }
}
