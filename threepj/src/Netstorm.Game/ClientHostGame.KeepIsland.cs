using System.Buffers.Binary;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 21차 캠페인 "Twisted Tide"의 시작·배치 호출·화면 표시·메뉴 연결이다.
namespace Netstorm.Client.Host;

/// <summary>캠페인 목록에서 고른 스테이지를 시작하고 웨이브 표시와 Game 메뉴 행을 그 판에 잇는 실제 Game 부분이다.</summary>
/// <remarks>본보기는 webpj의 netstorm.js(_startKeepIsland·_updateKeepIslandStatus)다. 2026-12-29 DN 2.495(DN-KYIS-01~04)에서 추가했다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>마지막으로 시작한 스테이지의 계획이다. 다시 시작할 때도 같은 계획을 쓰되 난이도는 그때의 값으로 바꾼다.</summary>
    private KeepIslandPlan? _keepIslandPlan;
    /// <summary>한 번 읽은 여섯 스테이지와 무한 모드의 자료다.</summary>
    private KeepIslandStages? _keepIslandStages;
    /// <summary>화면 문구 틀과 그것을 읽은 파일 경로다. 언어가 바뀌면 경로가 달라져 다시 읽는다.</summary>
    private (string Path, IReadOnlyDictionary<string, string> Texts)? _keepIslandTexts;
    /// <summary>지도 위쪽 가운데의 웨이브 표시 줄이다. 없으면 표시하지 않는다.</summary>
    private TutorialObjectiveGump? _keepIslandGump;

    /// <summary>현재 대본이 이 캠페인의 스테이지면 그 계획을 돌려준다.</summary>
    /// <param name="script">현재 미션 대본이다.</param>
    private KeepIslandPlan? KeepIslandPlanFor(MissionScript script) =>
        _keepIslandPlan is { } plan && string.Equals(script.Name, plan.Stage.Id, StringComparison.OrdinalIgnoreCase) ? plan : null;

    /// <summary>이 캠페인의 미션 시작 명령이면 스테이지를 시작하고 참을 돌려준다.</summary>
    /// <param name="input">메뉴 입력 사건이다.</param>
    /// <remarks>대본과 월드 파일을 만들어 넘겨야 하므로 일반 미션 시작보다 먼저 가로챈다. 앞 스테이지의 "다음 미션" 단추도 여기로 온다.</remarks>
    private bool BeginNativeKeepIsland(InputEvent input)
    {
        if ((input.Code & 0x03ffffff) != GuideMissionTransitions.BeginCommand || (input.Code & InputCode.Release) != 0 || input.Y <= 100) return false;
        string name = _scriptStrings.Resolve(unchecked((uint)input.Y));
        if (!KeepIslandStages.IsMission(name)) return false;
        StartKeepIsland(name); return true;
    }

    /// <summary>스테이지의 대본과 월드 fort를 만들어 일반 미션처럼 시작한다. 파일은 쓰지 않는다.</summary>
    /// <param name="name">미션 이름이다(KeepIsland1~7).</param>
    /// <remarks>자료나 바탕 요새를 읽지 못하면 기록만 남기고 화면을 그대로 둔다.</remarks>
    private void StartKeepIsland(string name)
    {
        var startup = _startup ?? throw new InvalidOperationException("Twisted Tide의 실제 설정 없음");
        var owner = _nativeGuideOwner ?? throw new InvalidOperationException("Twisted Tide의 실제 Guide owner 없음");
        var config = startup.Configuration;
        if (_keepIslandStages is null)
        {
            if (startup.Files.TryReadAllBytes(KeepIslandStages.DataPath) is not { } json) { ErrorLog.Note("Twisted Tide: 스테이지 자료 없음 " + KeepIslandStages.DataPath); return; }
            _keepIslandStages = KeepIslandStages.Parse(json, startup.Files.TryReadAllBytes(KeepIslandStages.EndlessPath) ?? []);
        }
        KeepIslandStages data = _keepIslandStages;
        if (data.Find(name) is not { } stage) { ErrorLog.Note("Twisted Tide: 자료에 없는 스테이지 " + name); return; }
        if (startup.Files.TryReadAllBytes(config.PathSpec("fortSpec", KeepIslandStages.BaseFort)) is not { } fort) { ErrorLog.Note("Twisted Tide: 바탕 요새 없음 " + KeepIslandStages.BaseFort); return; }
        // 난이도는 적의 체력과 시작 자금에 쓴다. 처음 시작할 때와 다시 시작할 때마다 그때의 값을 읽는다.
        _keepIslandPlan = new(data, stage, data.DifficultyHp(DifficultyRules.CurrentDifficulty(config)));
        var source = data.FileSource(stage, AssetTables.TypeTable, KeepIslandStages.WorldFort(fort, stage), config.PathSpec("fortSpec", stage.Id), path => startup.Files.TryReadAllBytes(path), () => DifficultyRules.CurrentDifficulty(config));
        _menuInput?.ShowTell("Blank");
        owner.Begin(stage.Id, demo: 0, mode: 0, source: source);
        _menuDirty = true;
    }

    /// <summary>미션 장치를 모두 설치한 뒤 스테이지의 시작 배치를 놓고 신전을 화면 가운데에 둔다. 다른 미션에서는 아무 일도 하지 않는다.</summary>
    /// <param name="session">조립 중인 실제 세션이다.</param>
    /// <param name="script">현재 미션 대본이다.</param>
    private void BuildNativeKeepIsland(HostSession session, MissionScript script)
    {
        // 다음 미션에서도 같은 관문을 쓰며, 이 캠페인이 아니면 항상 거짓이다.
        _surfaceGlobals.Construction.Hidden = query => _missionSession?.KeepIsland?.HidesPlacement(query) == true;
        _minimapGlobals.Colors.HiddenRows = 0;
        if (KeepIslandPlanFor(script) is not { } plan) return;
        // 다시 시작하면 이 자리로 바로 온다. 전에는 처음 시작할 때의 난이도가 남았다. 2026-12-30 DN 2.514(DN-KYIS-15)
        if (_startup is { } startup) _keepIslandPlan = plan = plan with { HitPoints = plan.Data.DifficultyHp(DifficultyRules.CurrentDifficulty(startup.Configuration)) };
        _minimapGlobals.Colors.HiddenRows = plan.Stage.HiddenRows;
        session.BuildKeepIslandWorld(plan, RecordKeepIslandWave);
        KeepIslandWorld island = session.KeepIsland ?? throw new InvalidOperationException("Twisted Tide 배치 실패");
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        // 사제가 없어 원본 규칙은 지도 한가운데를 고르므로 지킬 신전에서 시작한다. 객체를 볼 때의 원본 규칙(cpppj CameraHome::CenterOn)대로
        // 오른쪽 아래 좌표에서 크기를 모두 뺀 자리를 가운데로 삼는다. 전에는 빼지 않아 신전이 왼쪽 위로 치우쳤다. 2026-12-31 DN 2.516(DN-KYIS-17)
        ReadOnlySpan<byte> temple = storage.Pool.Slot(island.Temple); OriginalTypeRecord templeType = storage.Types[temple[RawSidPool.TypeOffset]];
        session.CameraWorldRedraw.Value = unchecked(session.CameraWorldRedraw.Value + 1);
        session.Gameplay.Camera.RequestCenter(BinaryPrimitives.ReadSingleLittleEndian(temple[14..]) - templeType.FootX, BinaryPrimitives.ReadSingleLittleEndian(temple[18..]) - templeType.FootY,
            _driver.Screen.Width, _driver.Screen.Height, session.LocalState.MetaRebuild);
        var distortion = new KeepIslandDistortion(storage.Pool, storage.Types, storage.Shapes, _worldShapesDb ?? throw new InvalidOperationException("Twisted Tide의 실제 그림 없음"),
            island.Look, () => session.PlayerProcessClock.Now);
        (_worldSprites ?? throw new InvalidOperationException("Twisted Tide의 실제 출력기 없음")).Distortion = distortion;
        session.WorldObjectMargin = distortion.Margin;
        // 업그레이드 중인 유닛은 마비 비트로 멈추지만 마비 표시는 그리지 않는다. 2026-12-29 DN 2.505(DN-KYIS-08)
        _worldSprites.StatusHidden = sid => session.KeepIslandUpgrades?.Busy(sid) == true;
        session.BindKeepIslandSound(name => _missionAudio?.PlayGlobal(name), (x, y, name) => _missionAudio?.PlayEffectAt(x, y, name, 0));
    }

    /// <summary>무한 모드의 최고 웨이브를 담는 설정 키다. 완료 표시와 같은 자리에 숫자로 적는다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    private const string KeepIslandBestKey = "Done" + KeepIslandStages.EndlessName;
    /// <summary>지금까지의 최고 웨이브다. 없으면 0이다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    private int KeepIslandBest => _startup is { } startup ? startup.Configuration.GetInt(KeepIslandBestKey) : 0;
    /// <summary>시작한 웨이브가 최고 기록이면 저장한다. 웨이브가 시작될 때마다 적으므로 도중에 나가도 남는다. 2027-01-01 DN 2.524(DN-KYIS-19)에서 추가했다.</summary>
    /// <param name="wave">1부터 센 웨이브 번호다.</param>
    private void RecordKeepIslandWave(int wave)
    {
        if (wave > KeepIslandBest) _startup?.Configuration.Set(KeepIslandBestKey, wave.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>일그러진 적의 색표를 현재 팔레트에 맞추고 지난 자리와 새 자리를 다시 그리게 한다.</summary>
    /// <param name="mission">현재 세션이다.</param>
    private void InvalidateKeepIslandEnemies(HostSession mission)
    {
        if (_worldSprites?.Distortion is not { } distortion || mission.KeepIsland is not { } island) return;
        distortion.SetPalette(_worldLogicalPalette);
        int[] pixels = mission.Gameplay.Camera.Snapshot.Pixels;
        distortion.Invalidate(rect => NativeRenderer.Invalidate(rect, 0), pixels[0], pixels[1], island.Enemies);
    }

    /// <summary>현재 언어의 목록 대본에서 화면 문구 틀을 읽는다. 그 언어 파일이 없으면 빈 글이다.</summary>
    /// <param name="key">문구의 키다.</param>
    private string KeepIslandTemplate(string key)
    {
        var startup = _startup ?? throw new InvalidOperationException("Twisted Tide 문구의 실제 설정 없음");
        string path = startup.Configuration.PathSpec("missionSpec", KeepIslandStages.ListName);
        if (_keepIslandTexts?.Path != path) _keepIslandTexts = (path, KeepIslandText.Read(startup.Files.TryReadAllBytes(path)));
        return _keepIslandTexts!.Value.Texts.GetValueOrDefault(key, "");
    }

    /// <summary>웨이브 번호와 카운트다운(또는 남은 적)을 지도 위쪽 가운데에 표시한다. 안내 창, 게임 메뉴, 지식 창, 도움말이 열려 있으면 지운다.</summary>
    /// <remarks>튜토리얼 목표 표시와 같은 자리에서 매 프레임 부른다. 값이 같으면 다시 만들지 않는다.
    /// 유닛의 오른쪽 클릭 메뉴에서는 cpppj·webpj처럼 남긴다. 2026-12-31 DN 2.515(DN-KYIS-16)에서 메뉴 수 대신 지식 창과 도움말만 보게 바꿨다.</remarks>
    private void UpdateKeepIslandStatus()
    {
        if (_mainMenu is not { } menu) { _keepIslandGump = null; return; }
        KeepIslandWorld? island = _missionSession?.KeepIsland;
        if (island is null) { _minimapGlobals.Colors.HiddenRows = 0; if (_keepIslandGump is null) return; }
        var tree = menu.Tree;
        bool visible = island is not null && _htmlText is not null && _htmlWindows is { State.Instances: 0 } && tree.LifeState is { CurrentDialog: 0, DialogCount: 0 }
            && !NativeGameMenuOpen() && !NativeArrowHelpOpen() && !_knowledgeCards.Any(token => McpShown(tree.Node(token)));
        string text = visible ? KeepIslandText.Status(island!.Status, KeepIslandTemplate) : "";
        if (text.Length == 0)
        {
            _keepIslandGump?.Clear(TutorialObjectiveHosts()); _keepIslandGump = null; return;
        }
        PaletteColorTable palette = _driver.Screen.Colors();
        (_keepIslandGump ??= new()).Sync(TutorialObjectiveHosts(), tree.Create.Entries[0], tree.Fonts.Get(0), ExtendedText.EncodeDisplayText(text), NativeMapView(),
            unchecked((byte)palette.Basic[7]), unchecked((byte)palette.Basic[0]), top: true);
    }

    /// <summary>검사 전용: 방어 시설을 짓지 않고 여섯 스테이지의 웨이브 진행과 승패를 확인한다. ui-script의 <c>script-command test-keep-island,인자</c>로만 온다.</summary>
    /// <param name="argument">kill이면 가려진 구역을 벗어난 적을 모두 전투 피해로 없앤다. clear면 나올 적까지 모두 내보내 지우고, defeat면 신전을 무너뜨린다. place·probe·hurt·money로 시작하면 <see cref="TestKeepIslandUpgrade"/>가 처리한다. 그 밖에는 상태만 적는다.</param>
    /// <remarks>피해는 포격과 같은 경로로 주므로 처치 수입과 집계도 함께 확인된다.</remarks>
    private void TestKeepIsland(string argument)
    {
        HostSession session = _missionSession ?? throw new InvalidOperationException("test-keep-island: 현재 미션 없음");
        KeepIslandWorld island = session.KeepIsland ?? throw new InvalidOperationException("test-keep-island: 21차 캠페인이 아님");
        if (argument.Split(' ') is { Length: > 1 } words) { TestKeepIslandUpgrade(session, words); return; }
        if (argument == "kill")
        {
            // 피해를 받는 동안 목록이 바뀌므로 사본을 돈다.
            foreach (int sid in island.Enemies.ToArray()) if (!island.Protects(sid)) _ = session.DamageWorldResult(sid, 60000, 0);
        }
        if (argument == "clear")
        {
            if (island.Waves.Phase == KeepIslandPhase.Wave) island.Waves.Advance(200);
            foreach (int sid in island.Enemies.ToArray()) session.DestroyWorldObject(sid, 0); // 지우는 동안 목록이 바뀌므로 사본을 돈다.
        }
        if (argument == "defeat") _ = session.DamageWorldResult(island.Temple, 1_000_000, 0);
        KeepIslandStatus status = island.Status; int temple = (session.Pool.Slot(island.Temple)[11] & 3) != 0 ? 0 : BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(island.Temple)[26..]);
        Console.Error.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"keep-island\t{status.Phase}\t{status.Wave}/{status.Waves}\tleft={status.Remaining}\tkills={island.Waves.Kills}\ttime={island.Waves.Elapsed:0.0}\ttemple={temple}\tbridges={island.Bridges.Count}\tsp={BitConverter.UInt32BitsToSingle(session.Sp.Get(KeepIslandWorld.Player))}\tsid={session.Pool.FreeCount}\tmoney={island.Waves.Money}\tbest={KeepIslandBest}"));
    }

    /// <summary>검사 전용: 건설 과정 없이 유닛을 놓고 업그레이드한 값을 읽는다. 업그레이드 자체는 제품의 메뉴나 Tell로만 시작한다.</summary>
    /// <param name="session">현재 21차 캠페인의 세션이다.</param>
    /// <param name="words">"place 이름 x y [소유자]"는 유닛(기본은 플레이어 것)을 놓고 SP 5,000을 준다. "hp SID"는 현재 HP만 적는다. "hurt SID HP"는 현재 HP를, "money SID SP"는 플레이어의 SP를 바꾼다. "probe SID"는 레벨·HP·피해·사거리·공급 반경을 표준 오류에 적는다.</param>
    /// <remarks>사거리와 공급 반경은 제품이 쓰는 같은 본문에 0.1칸씩 멀어지는 자리를 물어 잰다. 2026-12-29 DN 2.505(DN-KYIS-08)에서 추가했다.</remarks>
    private void TestKeepIslandUpgrade(HostSession session, string[] words)
    {
        RawSidPool pool = session.Pool; var culture = System.Globalization.CultureInfo.InvariantCulture; int sid;
        if (words[0] == "place")
        {
            sid = session.TestPlaceKeepIsland(words[1], float.Parse(words[2], culture), float.Parse(words[3], culture), words.Length > 4 ? uint.Parse(words[4], culture) : KeepIslandWorld.Player);
            Console.Error.WriteLine($"keep-place\t{words[1]}\t{sid}"); return;
        }
        sid = int.Parse(words[1], culture);
        if (words[0] == "hp") { Console.Error.WriteLine($"keep-hp\t{sid}\t{BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(sid)[26..])}"); return; }
        if (words[0] == "hurt") { RawSquidHitPoints.Set(pool, sid, int.Parse(words[2], culture)); return; }
        if (words[0] == "money") { session.Reward.AddSp(1, int.Parse(words[2], culture) - BitConverter.UInt32BitsToSingle(session.Sp.Get(1))); return; }
        KeepIslandUpgrades upgrades = session.KeepIslandUpgrades!; byte[] raw = pool.Slot(sid).ToArray(); KeepIslandUpgradeState? state = upgrades.State(sid);
        (float x, float y) = session.WorldGunTarget.Center(sid); double supply = 0, range = 0, plain = 0; bool gun = session.WorldGunTargetTypes[raw[10]].Range > 0;
        // 공급 반경은 가운데에서 오른쪽으로 가며 마지막으로 닿는 거리다.
        for (int step = 1; step <= 600 && !gun; step++) if (session.EnergySupply.Covers(sid, x + step * 0.1f, y, 0)) supply = step * 0.1;
        // 사거리는 첫 적을 왼쪽에 둔 자리에서 물어 마지막으로 찾은 거리다. 시설의 번호를 넘긴 값과 넘기지 않은(종류별) 값을 같은 순간에 잰다.
        int enemy = session.KeepIsland!.Enemies.FirstOrDefault(item => !session.KeepIsland.Protects(item));
        if (gun && enemy != 0)
        {
            float left = BinaryPrimitives.ReadSingleLittleEndian(pool.Slot(enemy)[14..]), top = BinaryPrimitives.ReadSingleLittleEndian(pool.Slot(enemy)[18..]) + (_surfaceGlobals.Storage.Types[raw[10]].FootY - 1) / 2f;
            // 캐논은 포구 높이가 표적의 가운데와 맞아야 하므로 세로도 0.5칸씩 옮겨 본다.
            for (int step = 10 * 13; step < 400 * 13; step++)
            {
                float x2 = left + step / 13 * 0.1f, y2 = top + (step % 13 - 6) * 0.5f;
                if (session.WorldGunTarget.FindTarget(x2, y2, raw[10], 6, 1, sid) != 0) range = step / 13 * 0.1;
                if (session.WorldGunTarget.FindTarget(x2, y2, raw[10], 6, 1) != 0) plain = step / 13 * 0.1;
            }
        }
        Console.Error.WriteLine(string.Create(culture, $"keep-probe\t{sid}\tlevel={upgrades.Level(sid)}\treason={state?.Reason}\tcost={state?.Cost}\thp={BinaryPrimitives.ReadInt32LittleEndian(raw.AsSpan(26))}\tmax={session.Reward.MaxHitPoints(sid)}\textra={raw[40]:x2}\tframe={raw[36]}\tscale={upgrades.Scale(sid):0.0}\trange={range:0.0}\tplain={plain:0.0}\tbase={session.WorldGunTargetTypes[raw[10]].Range}\tsupply={supply:0.0}\trefund={session.Reward.Plan(sid, 1, true).Refund}\tsp={BitConverter.UInt32BitsToSingle(session.Sp.Get(1))}\tenemy={enemy}:{(enemy == 0 ? 0 : BinaryPrimitives.ReadInt32LittleEndian(pool.Slot(enemy)[26..]))}"));
    }

    /// <summary>Game 메뉴의 "다음 웨이브 바로 시작" 행이다. 이 캠페인이 아니면 null이다. 카운트다운 때만 고를 수 있다.</summary>
    private (string Label, string Target, bool Enabled)? KeepIslandMenuRow() => _missionSession?.KeepIsland is { } island
        ? (GameMenuCompatibility.FontBytes(KeepIslandTemplate(KeepIslandText.NextWaveKey)), KeepIslandText.NextWaveTarget, island.Waves.Phase == KeepIslandPhase.Countdown) : null;

    /// <summary>"다음 웨이브 바로 시작"과 유닛 업그레이드 Tell을 처리한다. 창을 열지 않으며 카운트다운이 아니면 아무것도 바꾸지 않는다.</summary>
    /// <param name="target">Tell 대상이다.</param>
    /// <returns>이 대상이면 참이다.</returns>
    private bool DispatchKeepIslandTell(string target)
    {
        if (KeepIslandText.UpgradeSid(target) is { } sid) { _ = _missionSession?.KeepIslandUpgrades?.Request(sid); _menuDirty = true; return true; }
        if (!string.Equals(target, KeepIslandText.NextWaveTarget, StringComparison.OrdinalIgnoreCase)) return false;
        _missionSession?.KeepIsland?.Waves.StartNow(); _menuDirty = true; return true;
    }
}
