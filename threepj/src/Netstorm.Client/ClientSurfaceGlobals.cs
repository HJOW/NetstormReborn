using Netstorm.Core.Original;

// 실제 Client의 같은 표면/프로세스 저장소와 장기 장치 주소를 유지한다.
namespace Netstorm.Client;

/// <summary>미션 전에 만들고 미션 반납 뒤에도 유지하는 실제 Surface 소유자다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>Graph의각조회위치에서현재Client밀리초를읽는실제장치다.</summary>
    private readonly Func<uint> _milliseconds;
    /// <summary>같은 권한/게임 보조 전역을 소유하는 실제 Client다.</summary>
    public ClientGameplayGlobals Gameplay { get; }
    /// <summary>프로세스와 그래프가 같은 Frame 주소를 읽도록 보유하는 실제 시계다.</summary>
    public ClientClockGlobals Clock { get; }
    /// <summary>모든 미션과 장기 프로세스 Host가 빌리는 같은 커널이다.</summary>
    public Kernel Kernel { get; }
    /// <summary>미션 교체 때 새로 만들지 않는 Pool/공간/바람/자산 저장소다.</summary>
    public RawSurfaceStorage Storage { get; }
    /// <summary>섬 조회와 Fort owner 후처리가 미션 교체 뒤에도 빌리는 같은 모드/역할 상태다.</summary>
    public FortFinishOwnerState IslandModes { get; } = new();
    /// <summary>0059a8b0의 같은 장기 다시 그리기 DWORD다. 제품은 실제 Kencloud 상자를 제공한다.</summary>
    public UIntBox WorldRedraw { get; }
    /// <summary>같은 저장소의 장기 Host와 현재 Runtime 대여 슬롯이다.</summary>
    public RawProcessHostStorage Processes => Storage.Processes();

    /// <summary>프레임캐시를진행하지않고호출시점의같은GameClock/보정/정지값을읽는다.</summary>
    public double GameSeconds() => Clock.Clock.GameSeconds(_milliseconds());

    /// <summary>Frame캐시를사용하지않고선택시점의실제Client밀리초로벽시각을읽는다.</summary>
    public double WallSeconds() => Clock.Clock.WallSeconds(_milliseconds());

    /// <summary>현재 게임값을 초기화하지 않고 실제 권한/보조 전역과 Kernel/Frame/그래프 시각을 연결한다. 장기 장치를 설치한 뒤에만 Process 저장소를 만든다.</summary>
    /// <param name="installDevices">같은 Surface의 실제 장치를 첫 Process 생성 전에 설치한다. 콜백 실패는 뒷부분의 Host/시계 설치를 실행하지 않는다.</param>
    /// <param name="worldRedraw">같은 실제 화면 소유자의 다시 그리기 상자다. 독립 조합만 자체 상자를 만든다.</param>
    public ClientSurfaceGlobals(ClientGameplayGlobals gameplay, ClientClockGlobals clock, Kernel kernel, Func<uint> milliseconds, RawSurfaceTransmissionDevices? transmission = null, Action<ClientSurfaceGlobals>? installDevices = null, UIntBox? worldRedraw = null)
    {
        ArgumentNullException.ThrowIfNull(gameplay); ArgumentNullException.ThrowIfNull(clock); ArgumentNullException.ThrowIfNull(kernel); ArgumentNullException.ThrowIfNull(milliseconds);
        if (!ReferenceEquals(clock.LocalState.Gameplay, gameplay)) throw new ArgumentException("Surface와 실제 Client 시계의 Gameplay 소유자 불일치", nameof(clock));
        Gameplay = gameplay; Clock = clock; Kernel = kernel; _milliseconds = milliseconds;
        WorldRedraw = worldRedraw ?? new UIntBox();
        Storage = new RawSurfaceStorage(OriginalEdition.Patch1078, gameplay.Authority, gameplay.GameAux);
        Storage.BindChecking(new(() => gameplay.AiDebug.Checking.Value));
        if (transmission is not null) Storage.BindTransmissionDevices(transmission);
        installDevices?.Invoke(this);
        // 첫 Native Host 전에 같은 실제 펜스 장치만 연결하고 선택된 호출은 지연한다.
        if (Storage.UsesNativeTransmissionDevices()) BindNativeFenceDevices();
        Storage.BindGraphClock(GameSeconds);
        Processes.BindDevices(kernel, clock.Frame);
    }

    /// <summary>첫 World 전에 같은 Client 상세 owner와 실제 중앙 로그 장치를 연결한다.</summary>
    public void BindDisplayDiagnostics(Action<string, string, uint> assertion) => Storage.BindDisplayDiagnostics(Gameplay.AiDebug.AssertionDetail, assertion);
}
