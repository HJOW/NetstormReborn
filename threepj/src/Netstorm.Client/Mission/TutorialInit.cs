using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 TutorialInitState, TutorialInitGlobals, TutorialInitHooks 등 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>튜토리얼 초기화의 현재 이름과 80바이트 지역 저장소다.</summary>
public sealed class TutorialInitState
{
    /// <summary>원문 c_str처럼 getter가 복제하지 않는 현재 NUL 포함 이름 버퍼다.</summary>
    private byte[] _saveName = [0];
    /// <summary>기존 Guide의1바이트 문자열 표기를 이름 지정 시 원시 버퍼로 준비하며 조회/저장 중에는 새로 인코딩하지 않는다.</summary>
    public string Name { get => Encoding.Latin1.GetString(_saveName, 0, _saveName.Length - 1); set { ArgumentNullException.ThrowIfNull(value); _saveName = Encoding.Latin1.GetBytes(value + "\0"); } }
    /// <summary>실제 저장 장치만 같은 현재 원시 문자열 수명을 빌린다.</summary>
    internal byte[] SaveName => _saveName;
    public uint NamePrefix { get; set; }
    public byte[] Scratch { get; } = new byte[80];
    private readonly MissionStartState _start;
    private readonly MissionFrameGateState _gate;
    /// <summary>독립 입력 또는 Guide가 소유하는 현재 필드를 직접 사용한다.</summary>
    public TutorialInitState(MissionStartState? start = null, MissionFrameGateState? gate = null) { _start = start ?? new(); _gate = gate ?? new(); }
    /// <summary>튜토리얼 진행 플래그다.</summary>
    public uint Flags { get => _start.Flags; set => _start.Flags = value; }
    /// <summary>데모 실행 상태 값이다.</summary>
    public uint Demo { get => _gate.Demo; set => _gate.Demo = value; }
}

/// <summary>초기화가 공유하는 현재 전역이다.</summary>
public sealed class TutorialInitGlobals
{
    /// <summary>튜토리얼 번호와 데모 값을 담는 프레임 관문 상태다.</summary>
    private MissionFrameGateState _gate = new();
    /// <summary>미션 번호를 담는 튜토리얼 반납 전역이다.</summary>
    private TutorialMissionReleaseGlobals _release = new();
    /// <summary>현재 Guide와 반납이 사용하는 전역 필드를 같은 저장소로 결합한다.</summary>
    public void Bind(MissionFrameGateState gate, TutorialMissionReleaseGlobals release) { _gate = gate; _release = release; }
    /// <summary>현재 튜토리얼 번호다.</summary>
    public uint TutorialNumber { get => _gate.TutorialNumber; set => _gate.TutorialNumber = value; }
    /// <summary>현재 미션 번호다.</summary>
    public uint MissionNumber { get => _release.MissionNumber; set => _release.MissionNumber = value; }
    /// <summary>이미 본 튜토리얼을 기록하는 값이다.</summary>
    public uint TutorialSeen { get; set; }
    /// <summary>로그인 구독자 토큰이다.</summary>
    public uint LoginSubscriber { get; set; }
    /// <summary>초기 구독자 토큰이다.</summary>
    public uint InitialSubscriber { get; set; }
}

/// <summary>초기화가 순서대로 호출하는 현재 클라이언트의 실제 효과다.</summary>
public sealed class TutorialInitHooks
{
    /// <summary>남아 있는 템플릿을 비우는 장치다.</summary>
    public Action? ClearTemplates { get; init; }
    /// <summary>설정 값을 기본값과 함께 읽는 장치다.</summary>
    public Func<string, string?, string>? Get { get; init; }
    /// <summary>옵션을 초기 상태로 되돌리는 장치다.</summary>
    public Action? ResetOptions { get; init; }
    /// <summary>설정 키에 값을 쓰는 장치다.</summary>
    public Action<string, string>? Set { get; init; }
    /// <summary>지정한 요새의 적재를 요청하는 장치다.</summary>
    public Action<string>? RequestFort { get; init; }
    /// <summary>기술 헤더를 적용하는 장치다.</summary>
    public Action? Header { get; init; }
}

/// <summary>원본 004c3290 튜토리얼 Init의 순서와 현재 상태를 재현한다.</summary>
public static class TutorialInit
{
    /// <summary>실제 windArcher의 정수 비용을 안내 대본의 global.crossbowCost로 공개한다.</summary>
    public static void BindUnitCosts(ConfigInterface configuration, RiftTypeTable types)
    {
        int crossbow = types.Find("windArcher"); // 화면 이름 Crossbow에 대응하는 실제 자산 번호다.
        if (crossbow < 0) throw new InvalidOperationException("튜토리얼 크로스보우 TYPE 미설치");
        configuration.Configuration.Set("global.crossbowCost", ((int)types.Types[crossbow].Cost).ToString(System.Globalization.CultureInfo.InvariantCulture)); // 표시용 전역은 옵션 변경 알림/저장을 발생시키지 않는다.
    }
    /// <summary>장치 대리자가 없으면 예외를 던지고, 있으면 그대로 돌려준다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("Tutorial Init 실제 효과 누락");
    /// <summary>첫 NUL 앞까지만 잘라 돌려준다.</summary>
    private static string CString(string value) { int end = value.IndexOf('\0'); return end < 0 ? value : value[..end]; }

    /// <summary>현재 설정과 전역을 갱신하고 요새 요청 후 기술 헤더를 적용한다.</summary>
    public static void Initialize(TutorialInitState state, TutorialInitGlobals globals, TutorialInitHooks hooks)
    {
        Need(hooks.ClearTemplates)();
        globals.TutorialNumber = unchecked((uint)ConfigNumbers.ParseLong(Need(hooks.Get)("tutorialNumber", "0")));
        if (globals.TutorialNumber != 0) globals.TutorialSeen = 1;
        globals.MissionNumber = unchecked((uint)ConfigNumbers.ParseLong(Need(hooks.Get)("missionNumber", "0")));
        string demo = Need(hooks.Get)("demo", null);
        if (CString(demo).Length != 0) state.Demo = unchecked((uint)ConfigNumbers.ParseLong(demo));
        Need(hooks.ResetOptions)();
        string name = CString(state.Name);
        byte[] bytes = Encoding.Latin1.GetBytes(name);
        if (bytes.Length >= state.Scratch.Length) throw new InvalidOperationException("Tutorial Init 이름80BYTE 초과");
        bytes.CopyTo(state.Scratch, 0); state.Scratch[bytes.Length] = 0;
        // C locale에서 ASCII 대문자만 소문자로 바꾸고 첫 글자는 다시 대문자로 만든다.
        for (int i = 0; i < bytes.Length; i++) if (state.Scratch[i] is >= (byte)'A' and <= (byte)'Z') state.Scratch[i] += 32;
        if (bytes.Length != 0 && state.Scratch[0] is >= (byte)'a' and <= (byte)'z') state.Scratch[0] -= 32;
        state.NamePrefix = BinaryPrimitives.ReadUInt32LittleEndian(state.Scratch);
        Need(hooks.Set)("fileName", Encoding.Latin1.GetString(state.Scratch, 0, bytes.Length));
        globals.LoginSubscriber = globals.InitialSubscriber;
        string fort = CString(Need(hooks.Get)("loadFort", CString(state.Name)));
        if (Encoding.Latin1.GetByteCount(fort) >= 256) throw new InvalidOperationException("Tutorial Init loadFort256BYTE 초과");
        Need(hooks.RequestFort)(fort); Need(hooks.Header)(); state.Flags |= 1;
    }
}
