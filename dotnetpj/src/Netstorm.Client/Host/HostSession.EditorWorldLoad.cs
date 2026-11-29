using Netstorm.Core.Original;

// 같은 실제 Session 자료에서 원문 World 시작/기존 Fort 부모/Graph 이후 종료를 실행한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignWorldRuntime.LoadExistingFort의 동일 자료·한 번 적재·부분 실패 순서다.</summary>
public sealed partial class HostSession
{
    /// <summary>Source 적재9단계와 구별되는 실제 World 적재 시작/실패 래치다.</summary>
    private bool _editorWorldLoadStarted;
    /// <summary>현재 World 적재가 진행 중인지다. 실패 시 원문의 선행 true를 유지한다.</summary>
    private bool _editorWorldLoading;
    /// <summary>실제 Fort/Graph 이후 종료가 완료된 World 플래그다. Source NativeLoaded와 별개다.</summary>
    private bool _editorWorldLoaded;
    /// <summary>원문 World의 최초 true이며 화면 소비 전까지 유지하는 changed다.</summary>
    private bool _editorWorldChanged = true;
    /// <summary>같은 실제 World의 현재 적재 진행을 조회한다.</summary>
    public bool EditorWorldLoading => _editorWorldLoading;
    /// <summary>같은 실제 World의 Graph 이후 종료 완료를 조회한다. Source 적재 완료를 뜻하지 않는다.</summary>
    public bool EditorWorldLoaded => _editorWorldLoaded;
    /// <summary>같은 원문 changed를 한 번 소비한다.</summary>
    public bool TakeEditorWorldChanged() => RawWorldLoadLifecycle.TakeChanged(ref _editorWorldChanged);

    /// <summary>실제 World 시작→CoreData/회복 외곽→기존 Fort/Graph(false)→World 종료를 한 번 실행한다. 실패 뒤 중복 적재를 허용하지 않는다.</summary>
    /// <param name="world">현재 Pool을 빌리고 실제 Template·네 자식·지형·Graph가 연결된 Fort 부모다.</param>
    /// <param name="beforeWorld">World 시작 뒤 실행할 현재 CoreData 읽기/지역 회복의 실제 부모다.</param>
    /// <param name="alternate">원문의 신규 Fort 분기 인자다. 기존 파일은0이며 값을 그대로 전달한다.</param>
    public void LoadExistingEditorWorld(RawFortWorldLoad world, Action beforeWorld, int alternate = 0)
    {
        RequireEditorFileLifetime(); ArgumentNullException.ThrowIfNull(world); ArgumentNullException.ThrowIfNull(beforeWorld);
        if (!ReferenceEquals(world.Pool(), Pool)) throw new ArgumentException("Editor World의 같은 실제 Pool 필요", nameof(world));
        if (_editorWorldLoadStarted) throw new InvalidOperationException("일반Fort 동일 World의 중복/실패 후 설치 재실행");
        _editorWorldLoadStarted = true;
        RawWorldLoadLifecycle.Begin(_editorWorldLoaded, ref _editorWorldLoading, TerrainBookkeeping, SetWorldLoadingDepth);
        beforeWorld();
        world.Load(alternate);
        RawWorldLoadLifecycle.FinishAfterGraph(ref _editorWorldLoading, ref _editorWorldLoaded, ref _editorWorldChanged, TerrainBookkeeping, SetWorldLoadingDepth);
    }
}
