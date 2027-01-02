using System.Diagnostics;
using System.Text;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Client.Scripting;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostEditorSelection 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>
/// 메인 Edit의 현재 Fort 이름·목록·다음 State를 같은 Client 수명에 보유한다. 목록과 파일 읽기는 편집 작업본의 이관 장부를 거치며
/// 그 작업본 장치(<see cref="Workspace"/>)를 새 이름 확인 등 다른 Edit 소비자가 함께 쓴다. (작업본 연결은 2026-11-01 0.126)
/// </summary>
public sealed class HostEditorSelection : IDisposable
{
    /// <summary>편집 선택이 사용하는 시작 장면이다.</summary>
    private readonly HostStartupScene _startup;
    /// <summary>명령 문자열을 만들 때 쓰는 순환 문자열 버퍼다.</summary>
    private readonly ScriptStringRing _strings;
    /// <summary>지정한 이름의 안내 명령을 실행하는 동작이다.</summary>
    private readonly Action<string> _tell;
    /// <summary>같은 Client의 선택 전역과 향후 State 실행 블록이다.</summary>
    public FortSelectionGlobals State { get; }
    /// <summary>다음 파일 선택에 사용하는 실제 pending 이름이다.</summary>
    public string PendingName { get => FortNames.Pending(); private set => WriteName(FortNames.PendingMemory.Span, value); }
    /// <summary>월드 설치 시 바뀌는 현재 Fort 이름이다.</summary>
    public string CurrentName { get => FortNames.Current(); set => WriteName(FortNames.CurrentMemory.Span, value); }
    /// <summary>Native State와 같은 두 이름 할당이다. 선택기를 반납해도 외부 Client 소유자는 유지된다.</summary>
    public ClientFortGlobals FortNames { get; }
    /// <summary>월드 해제 후에도 남는 현재 사용자 이름이다.</summary>
    public string UserName { get; set; } = "";
    /// <summary>실제 맵 파일과 같은 Config를 쓰는 목록이다.</summary>
    public SoloMapCatalog Catalog { get; }
    /// <summary>목록·읽기·새 이름 확인이 공유하는 편집 작업본과 이관 장부다. 이 선택기가 수명을 소유한다.</summary>
    public EditorCatalogWorkspace Workspace { get; }
    /// <summary>편집 맵을 nsmap으로 읽고 저장하는 저장소다. 미션 읽기도 같은 폴더를 쓴다. (2026-12-31 2.518)</summary>
    public EditorMapStore Maps { get; }
    /// <summary>nsmap을 열 수 없어 편집을 시작하지 않았을 때 맵 이름과 이유를 알린다.</summary>
    public Action<string, NsmapException>? MapRefused { get; set; }
    /// <summary>고른 맵을 열기 직전에 부른다. 떠 있는 맵 목록 창을 닫는 데 쓴다. (2027-01-01 2.522)</summary>
    public Action? MapOpening { get; set; }

    /// <summary>
    /// 실제 파일·설정·스크립트 큐와 Tell 표시 장치를 빌린다. <paramref name="workspace"/>를 생략하면 시작 자산 폴더의 형제 작업본을 쓰며,
    /// 주어진 작업본의 소유권은 이 선택기가 넘겨받아 <see cref="Dispose"/>에서 반납한다.
    /// </summary>
    /// <param name="sharedTemplates">실제Client의직렬화버전/이름표를목록의두임시manager가함께빌린다. null인독립호출만자체owner를쓴다.</param>
    /// <param name="fortNames">실제 Client 장기 이름 owner다. 독립 호출만 새 owner를 만든다.</param>
    public HostEditorSelection(HostStartupScene startup, ScriptStringRing strings, Action<string> tell, uint[]? next = null, EditorCatalogWorkspace? workspace = null, CampaignTemplateStorage? sharedTemplates = null, ClientFortGlobals? fortNames = null, EditorImportLoading? importLoading = null, Memory<byte>? stateNext = null)
    {
        _startup = startup; _strings = strings; _tell = tell; State = stateNext is { } selected ? new FortSelectionGlobals(selected) : new FortSelectionGlobals(next); FortNames = fortNames ?? new();
        Workspace = workspace ?? new EditorCatalogWorkspace(startup.Files);
        Maps = new EditorMapStore(Workspace, startup.Configuration) { Changed = () => Catalog?.Invalidate() };
        _importLoading = importLoading;
        if (importLoading is not null) Workspace.SetImportProgress(importLoading.Progress);
        string language = startup.Configuration.Configuration.Get("currentLanguage") ?? "english";
        byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + language);
        var translation = bytes == null ? null : Netstorm.Assets.XlatTable.FromFileBytes(bytes);
        // 맵 목록 번역 결과를 원문 표시 BYTE로 부호화해 Tell 메뉴 라벨과 같은 인코딩을 쓴다. 2026-12-22 DN-OPTTR-1-03
        Catalog = new SoloMapCatalog(startup.Files, startup.Configuration, new SoloMapCatalogEffects
        {
            SerializationGlobals = sharedTemplates?.SerializationGlobals,
            SectionNames = sharedTemplates?.SectionNamesOwner,
            // 이름 변경의 dirty와 HTML 목록의 키 선택을 같은 장기 Client 물리에 연결한다.
            ListState = FortNames.Catalog,
            FileSpec = FortNames.FileSpec,
            FileSpecKey = FortNames.SelectedFileSpec,
            TypeCount = () => PatchTypeCount,
            AllocationBytes = ClientAllocationBytes.ReadCurrent,
            UserName = () => UserName,
            Translate = text => Encoding.Latin1.GetString(ExtendedText.EncodeDisplayText(translation?.Translate(text) ?? text)),
            EnumeratePaths = pattern =>
            {
                // 최초 Edit 이관이 필요할 때만 같은 로딩 창을 열고, 끝나면 해당 창만 닫는다.
                bool needs = Workspace.NeedsImport(pattern);
                if (needs) _importLoading?.Start();
                try { return State.Mode != 0 ? Maps.Enumerate(pattern) : Workspace.Enumerate(pattern); } // 멀티플레이 요새 목록은 기존 .fort만 본다.
                finally { if (needs) _importLoading?.Close(); }
            },
            ReadFile = path => State.Mode != 0 ? Maps.ReadForList(path) : Workspace.Read(path), // 분류와 상태도 nsmap의 지도를 먼저 읽는다.
        });
        // 5차: Edit 목록 개수 제한(원문 50)을 없앤다. 긴 목록은 50행 창으로 스크롤한다.
        // 근거: cpppj/src/client/UberGump.cpp 379행(`UserData` 정책에서 int32 최대로 올린다).
        // 2026-11-12 0.386에서 L4a menu-edit 비교(mover 행 누락)로 연결했다.
        Catalog.State.Limit = int.MaxValue;
    }

    /// <summary>편집할 수 있는 맵의 표시 행을 한 번 읽는다. 순서와 파일 규칙은 원래 목록(<c>*SOLOLIST*</c>)과 같다.</summary>
    /// <remarks>근거: cpppj UberGump::OpenMapList. 2027-01-01 2.522에서 추가했다.</remarks>
    public IReadOnlyList<SoloMapRow> ReadMapRows()
    {
        var rows = new List<SoloMapRow>(); Catalog.State.Dirty = 1; Catalog.SelectFileSpec(true); Catalog.List.Refresh(2);
        // 모든 행을 원래 순서로 읽는다.
        for (int index = 0; Catalog.List.Row(index, CurrentName, PendingName) is { } row; index++) rows.Add(row);
        Catalog.State.Dirty = 1; Catalog.SelectFileSpec(false); // 다른 목록이 쓰는 파일 규칙과 다음 열기의 다시 읽기를 원래대로 둔다.
        return rows;
    }

    /// <summary>
    /// 10.78 TYPE 표의 개수다. 맵 목록의 임시 Template이 파일 서명 검사에서 읽는다.
    /// 실제 TYPE 표(<c>RiftTypeTable</c>, F1)가 들어오면 그 현재 개수로 바꾼다. (2026-11-02 TS6)
    /// </summary>
    private const int PatchTypeCount = 188;

    /// <summary>기존 문자열 호환 API도 같은 UTF-8 이름에 NUL까지만 쓰고 뒤의 미작성 물리를 보존한다.</summary>
    private static void WriteName(Span<byte> target, string value)
    {
        ArgumentNullException.ThrowIfNull(value); int nul = value.IndexOf('\0'); ReadOnlySpan<char> text = value.AsSpan(0, nul < 0 ? value.Length : nul);
        if (Encoding.UTF8.GetByteCount(text) >= target.Length) throw new ArgumentOutOfRangeException(nameof(value), "Fort 이름256BYTE NUL 범위 초과");
        int length = Encoding.UTF8.GetBytes(text, target); target[length] = 0;
    }

    /// <summary>최초 Edit 이관 표시 장치다. 없으면 기존처럼 목록만 만든다.</summary>
    private readonly EditorImportLoading? _importLoading;
    /// <summary>작업본 장부 잠금을 반납한다. 기록된 장부와 작업본은 보존한다.</summary>
    public void Dispose() => Workspace.Dispose();

    /// <summary>실제 입력 큐의 편집 선택을 같은 목록과 Tell에 전달한다.</summary>
    public bool Dispatch(InputEvent input)
    {
        // 편집할 맵이면 상태를 바꾸기 전에 파일을 열 수 있는지 본다.
        if ((input.Code & 0x03ffffff) == FortSelection.ReadFort && (input.Code & InputCode.Release) == 0 && State.Mode != 0)
        {
            string name = _strings.Resolve(unchecked((uint)input.Y));
            try { Maps.Check(name); }
            catch (NsmapException error) { MapRefused?.Invoke(name, error); return true; }
            MapOpening?.Invoke();
        }

        return FortSelection.Dispatch(input, State, new FortSelectionHooks
        {
            ResolveString = _strings.Resolve,
            LastEditPath = () => _startup.Configuration.PathSpec("lastEditFort"),
            Pending = name => PendingName = FortSelection.PendingName(name, () => Debug.WriteLine("Fort pending 이름의 점 진단")),
            Refresh = mode => Catalog.List.Refresh(mode), Tell = _tell,
            // 5차: 이동 행은 목록 창을 옮기고 같은 캐시로 다시 표시한다. 범위는 표시 때 창에 맞춘다.
            ScrollMapList = delta =>
            {
                Catalog.State.WindowFirst = Math.Max(0, Catalog.State.WindowFirst + delta);
                Catalog.State.KeepCache = true;
                _tell("LoadEditable");
            }
        });
    }

    /// <summary>시험 전투를 닫은 뒤 현재 지도를 대기 이름으로 두고 편집 State1을 예약한다.</summary>
    /// <remarks>사용법은 Return to Editing 명령이 Guide를 닫은 뒤 호출한다. 근거: cpppj EditorTestBattle.cpp의 복귀 분기
    /// (pending 현재 이름 → 선택 mode 2 → RequestFortEdit)다. 2026-12-19 2.296에서 추가했다.</remarks>
    public void PrepareReturnFromTestBattle()
    {
        PendingName = CurrentName;
        State.Mode = 2;
        FortSelection.RequestEdit(State, new FortSelectionHooks());
    }

    /// <summary>
    /// Fort State 소비는 실제 메뉴 분배기가 맡는다. 이 선택기는 다음 State를 직접 해석하지 않는다.
    /// </summary>
    /// <remarks>
    /// 2026-12-05 1.797에서 Edit 선택의 next를 같은 Client 144BYTE에 별칭하고 메뉴 분배기가 먼저 소비하도록 바꾸면서
    /// 이 선택기의 중복 미연결 예외를 제거했다. 남은 State(4/7 등)는 다음 프레임의 실제 분배기가 원문 순서로 처리한다.
    /// </remarks>
    public void Poll()
    {
        // 선택기는 현재 이름/목록만 유지하며 State.Next를 소비하지 않는다.
    }
}
