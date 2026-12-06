using System.Text;
using Netstorm.Client.Gump;

// 진행 안내를 실제 공통 HTML 창과 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 공통 트리의 진행 창을 생성·갱신하고 지연 정리와 반납 수명을 관리한다.</summary>
public sealed class HostMissionLoading : IDisposable
{
    /// <summary>현재 공통 창 트리다.</summary>
    private readonly HostMainMenu _menu;
    /// <summary>현재 HTML 전역과 본문 장치다.</summary>
    private readonly HostHtmlWindows _windows;
    /// <summary>현재 실제 전체 창 생성기다.</summary>
    private readonly HostHtmlFactory _factory;
    /// <summary>현재 실제 HTML 메타 처리기다.</summary>
    private readonly HtmlWindowMetadata _metadata;
    /// <summary>화면 변경을 상위 소유자에게 알린다.</summary>
    private readonly Action _changed;
    /// <summary>이미 명시 반납된 선택 로딩 UI인지다. 반납 뒤 Show/Close/Retire 재호출을 막는다.</summary>
    private bool _retired;

    /// <summary>동일한 창 트리·HTML 장치와 화면 변경 통지를 빌린다.</summary>
    public HostMissionLoading(HostMainMenu menu, HostHtmlWindows windows, HostHtmlFactory factory, Action changed)
    {
        _menu = menu ?? throw new ArgumentNullException(nameof(menu));
        _windows = windows ?? throw new ArgumentNullException(nameof(windows));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _changed = changed ?? throw new ArgumentNullException(nameof(changed));
        _metadata = new HtmlWindowMetadata(factory.MetadataHooks);
    }

    /// <summary>현재 serial의 살아 있는 실제 공통 노드만 찾는다.</summary>
    private uint Reference(uint serial)
    {
        if (serial == 0) return 0;
        // 원본처럼 루트 칸을 제외하고 삭제 대기 노드는 건너뛴다.
        for (int index = 1; index < _menu.Tree.Create.Entries.Length; index++)
        {
            uint token = _menu.Tree.Create.Entries[index]; var node = _menu.Tree.Node(token);
            if (token != 0 && node is not null && node.Serial == serial && (node.Flags & 0x10000) == 0) return token;
        }
        return 0;
    }

    /// <summary>선택한 토큰의 전체 HTML 부모를 읽는다.</summary>
    private HtmlWindowGumpNode Node(uint token) => _menu.Tree.Node(token) as HtmlWindowGumpNode
        ?? throw new InvalidOperationException("진행 안내의 실제 전체 HTML 부모 없음");

    /// <summary>실제 1024BYTE 버퍼에서 메타를 처리하고 현재 첫 NUL 앞 본문을 반환한다.</summary>
    private string Metadata(uint token, string source)
    {
        byte[] buffer = new byte[1024];
        Encoding.Latin1.GetBytes(source, buffer);
        _metadata.Process(token, buffer);
        int length = Array.IndexOf(buffer, (byte)0);
        if (length < 0) throw new InvalidOperationException("진행 안내 메타의 종료 NUL 없음");
        return Encoding.Latin1.GetString(buffer, 0, length);
    }

    /// <summary>선택한 로딩 UI가 이미 반납됐는지 조회한다.</summary>
    public bool Retired => _retired;

    /// <summary>현재 살아 있는 진행 창이 열려 있는지 조회한다. 반납 뒤에는 거짓이다.</summary>
    public bool IsOpen => !_retired && Reference(_windows.State.TransientSerial) != 0;

    /// <summary>반납 뒤 모든 상태 전이·표시 호출을 거부한다.</summary>
    private void EnsureActive()
    {
        if (_retired) throw new InvalidOperationException("이미 반납한 미션 로딩 UI 재호출");
    }

    /// <summary>현재 메시지를 실제 HTML 창에 표시하거나 기존 창을 갱신한다.</summary>
    public uint Show(string formatted, Func<string> cancelText)
    {
        EnsureActive();
        uint serial = ClientMissionLoading.Show(_windows.State, formatted, new()
        {
            CancelText = cancelText, FindSerial = Reference, Node = Node, Metadata = Metadata,
            Body = _windows.Window.SetBody,
            Create = (source, flags, width, height) => _factory.Factory.Show(source, flags, unchecked((uint)width), unchecked((uint)height))
        });
        _changed();
        return serial;
    }

    /// <summary>현재 살아 있는 진행 창을 Kill하고 serial을 비워 일반 정리를 기다린다.</summary>
    public void Close()
    {
        EnsureActive();
        uint token = Reference(_windows.State.TransientSerial);
        if (token != 0) _menu.Tree.Lifetime.Kill(token);
        _windows.State.TransientSerial = 0;
        _changed();
    }

    /// <summary>열린 진행 창을 닫고 이 로딩 UI 선택 수명을 영구 반납한다. 반납 뒤 Show/Close/Retire는 예외로 거부한다.</summary>
    public void Retire()
    {
        EnsureActive();
        Close();
        _retired = true;
    }

    /// <summary>소유자 정리를 위한 멱등 반납이다. 이미 반납된 경우에는 추가 예외 없이 종료한다.</summary>
    public void Dispose()
    {
        if (!_retired) Retire();
    }
}
