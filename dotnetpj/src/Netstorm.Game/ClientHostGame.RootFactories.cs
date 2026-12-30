using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Audio;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// RU-3b Root와 생산과 채팅과 메시지 공장을 실제 Root가 만들고 소유한다. 0.987에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 미션 Root가 소유하는 NSInfo와 메시지 공장 집합이다. 진입할 때 만든다.</summary>
    private HostRootFactorySet? _rootFactories;

    /// <summary>같은 메뉴 주인과 저장소로 Root와 메시지 공장을 만들고 실제 Root에 묶는다.</summary>
    /// <param name="storage">같은 실제 풀과 자산 저장소다.</param>
    /// <remarks>2026-11-25 0.987에서 RU-3b용으로 추가했다. 근거: cpppj RawMenuControls.cpp의 BindNs와 UberGump.cpp 2200행의 바깥 읽기. 생산 공장은 세션 장치(0.825~0.837·BuildProductionWorldDevices), 채팅 공장은 메뉴 경로(_nativeChatWindows)로 이미 소유하므로 여기서는 Root와 메시지 공장만 만든다.</remarks>
    private HostRootFactorySet EnsureRootFactories(RawSurfaceStorage storage)
    {
        var menu = _mainMenu ?? throw new InvalidOperationException("Root 공장의 실제 메뉴 owner 없음");
        var text = _htmlText ?? throw new InvalidOperationException("Root 공장의 실제 본문 owner 없음");
        if (_rootFactories is { } current)
        {
            if (!current.Borrows(menu.Tree, text, _nsInfoGlobals, _gameplay, storage))
                throw new InvalidOperationException("미션 Root 공장 재사용의 같은 장기 소유자 필요");
            return current;
        }
        var menus = _htmlMenus ?? throw new InvalidOperationException("Root 공장의 실제 메뉴 열 owner 없음");
        var startup = _startup ?? throw new InvalidOperationException("미션 진입에 시작 화면 없음");
        var audio = _missionAudio ?? throw new InvalidOperationException("Root 음향의 실제 미션 음향 없음");
        // 같은 문자열 저장소를 바깥 UI 장치가 공유한다. VFS 고리와 수명을 분리하지 않는다.
        var strings = new Dictionary<uint, string>();
        uint nextString = 0x2000000u;
        // 문자열을 새 토큰에 등록하고 그 토큰을 돌려준다.
        uint StoreString(string value)
        {
            uint token = nextString;
            nextString++;
            strings.Add(token, value);
            return token;
        }

        // 원본 xlat 표의 같은 현재 언어 번역이다. 없으면 원문을 보존한다.
        string Translate(string value)
        {
            byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + (startup.Configuration.Configuration.Get("currentLanguage") ?? "english"));
            var table = bytes is null ? null : Netstorm.Assets.XlatTable.FromFileBytes(bytes);
            return table?.Translate(value) ?? value;
        }

        // 원문 바깥 전역 읽기다. UberGump.cpp 2200행의 같은 주소 분기를 따른다.
        uint ReadOuter(uint address)
        {
            if (HostNsInfoExternalRead.TryRead(address, menu.BackgroundType, _driver.Screen.Colors(), out uint value)) return value;
            // 유닛 제외 메뉴의 TYPE 별칭은 같은 Gameplay 저장소의 현재 값이다. 2026-12-23 RU-3a에서 추가했다.
            if (Netstorm.Client.Gump.NativeBattleTypeAliases.TryRead(_gameplay.GameAux, address, out uint alias)) return alias;
            return address switch
            {
            // 전체 부모가 준비한 뒤에는 같은 생산 전역을 현재 조회한다. 부모가 없는 기존 직접 진입에서만 종전 메뉴 준비값을 쓴다.
            0x5ca920u => _productionGlobals.BackgroundType != 0 ? _productionGlobals.BackgroundType : menu.BackgroundType,
            0x5ca924u => _productionGlobals.BackgroundType != 0 ? _productionGlobals.BackgroundFrame : 1u,
            // 0x5c85c8은 원본 MetadataMode다. 시험의 Basic[5] 대신 실제 전역을 읽는다.
            0x5c85c8u => _localState.MetadataMode.Value,
            0x542714u => _nsInfoGlobals.LeaveMenuCommand,
            0x542960u => 0x0200009bu,
            0x5429dcu => _nsInfoGlobals.KickoffCommand,
            0x542b80u => _nsInfoGlobals.SortOptionsCommand,
            0x542b7cu => _nsInfoGlobals.SetOptionCommand,
            0x5429e0u => _nsInfoGlobals.ExcludeTypeCommand,
            0x5429e4u => _nsInfoGlobals.RestoreTypeCommand,
            0x5427a8u => 0x0200002cu,
            _ => throw new InvalidOperationException("Root 바깥 UI 읽기 확장:" + address.ToString("x")),
            };
        }
        var nsBase = menu.Tree.EventHooks.Handle ?? throw new InvalidOperationException("NSInfo의 실제 기본 Gump 입력 없음");
        var baseDevices = new HostNsInfoDevices
        {
            HandleOwned = (owner, token, code, first, second) => owner.HandleDispatch(token, code, first, second, _challenge, nsBase),
            Read = ReadOuter,
            DrawPlayerButton = (token, target, _, background) => DrawNativePlayerInfoButton(menu.Tree, ReadOuter, token, target, background),
            // NSInfo는 번역문을 Latin1 글꼴 바이트로 쓴다. 한글·가나는 표시 바이트로 바꿔 넘긴다(한국어 메타의 "구역 1의 플레이어"가 "?? 1? ????"이던 결함, 2026-12-24 DN 2.440).
            Translate = value => HostSaveFortDialog.DisplayLatin1(Translate(value)),
            StoreText = StoreString,
            Text = token => strings[token],
            FormatZone = (format, server, zone) => format.Replace("%s", server, StringComparison.Ordinal).Replace("%d", zone.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal),
            Changed = () => _menuDirty = true,
            ObjectOwner = sid =>
            {
                if (sid > 65535 || sid >= (uint)storage.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "NSInfo 참가자 SID의 실제 Pool 범위");
                return storage.Pool.Slot(unchecked((int)sid))[0x22];
            },
            TechWeight = core => ClientMetaCoreWeight.Weight(core.Span, () => storage.Types.Count, index => (storage.Types[index].TechBitIndex, storage.Types[index].Level)),
            RankPicture = RankPicture,
            Describe = type => DescribeType(startup, storage, type, Translate),
            Assertion = line => ErrorLog.Note("NSInfo 원문 진단 줄: " + line),
            PlayerSubscriber = () => _subscriberGlobals.MySubscriber.Value,
            PlayerAuxiliary = value => _gameplay.StateAuxFC4.Value = value,
            // 참가자·전투 옵션 변경을 67h 자료 패킷으로 보낸다. 그전에는 목록에 쌓기만 해 상대에게 전달되지 않았다. (2026-12-20 2.343)
            PlayerData = (battle, options, kind) => ClientMetaDataSender.Send(battle, options, kind, SendNativeMetaPacket),
            BattleData = (battle, options, kind) => ClientMetaDataSender.Send(battle, options, kind, SendNativeMetaPacket),
        };
        HostNsInfoWindows? created = null;
        // 메타 지도의 참가자 섬 오른쪽 클릭도 같은 참가자 메뉴 장치를 쓴다(cpppj BindMetaObjectInput의 playerMenu). 2026-12-24 DN 2.416에서 추가했다.
        _nativeMetaParticipantMenu = (index, point) => OpenNativeMetaParticipantMenu(menu, menus, ReadOuter, Translate, index, point);
        var rootHooks = new HostNsInfoRootDevicesHooks
        {
            SendStatus = packet => _ = SendNativeMetaPacket(packet.ToArray()),
            KickoffSound = () => _ = audio.PlayAmbient("chalKickedoff.wav", 0, 0, 0, 1, 0), // 원문도 우선순위 1이다. 2026-12-27 DN 2.486
            BattleGuySound = () => audio.PlayGlobal("guy.wav"),
            // 전투 방 참가자 메뉴·카메라·전투 옵션 메뉴를 잇는다. 그전에는 누르면 예외로 종료했다. (2026-12-23 RU-3a)
            ParticipantMenu = (index, point) => OpenNativeMetaParticipantMenu(menu, menus, ReadOuter, Translate, index, point),
            CenterOnSid = sid => CenterNativeMenuObject(sid),
            // 메뉴 위치는 창 좌표가 아니라 논리 화면 좌표다.
            MousePoint = LogicalPointer,
            BaseInput = (_, _, _) => 0u,
            MetaRootLayout = token => (created ?? throw new InvalidOperationException("NSInfo 배치의 실제 창 없음")).LayoutMetaRoot(token, _challenge),
            MetaChildLayout = (kind, token) => LayoutMetaChild(created ?? throw new InvalidOperationException("NSInfo 배치의 실제 창 없음"), kind, token),
            PlayerMenuBegin = () => menus.Widgets.BeginFancy(),
            PlayerMenuAttach = () => AttachNativeMetaMenu(menu, menus),
            PlayerMenuTitle = title => menus.Controls.AddTitle(Bytes(title)),
            PlayerMenuItem = (label, code, parameter) => menus.Controls.AddText(Bytes(label), code, parameter, true, true, false),
            BattleSortMenu = battle => NativeBattleInfoMenus.BuildBattleSortMenu(battle, BattleMenuHooks(menu, menus, storage, ReadOuter, Translate)),
            BattleOptionsMenu = (battle, options) => NativeBattleInfoMenus.BuildBattleOptionsMenu(battle, options, BattleMenuHooks(menu, menus, storage, ReadOuter, Translate)),
            BattleExcludeMenu = (_, _) => NativeBattleInfoMenus.BuildBattleExcludeMenu(BattleMenuHooks(menu, menus, storage, ReadOuter, Translate)),
            BattleOptionMenu = (_, options, index) => NativeBattleInfoMenus.BuildBattleOptionMenu(options, index, BattleMenuHooks(menu, menus, storage, ReadOuter, Translate)),
            BattleRemoveMenu = type => NativeBattleInfoMenus.BuildBattleRemoveMenu(type, BattleMenuHooks(menu, menus, storage, ReadOuter, Translate)),
        };
        var messageHooks = new UberMessageProbeHooks
        {
            BackgroundName = NativeHudBackgroundName,
            StoredText = token => strings[token],
            StoreText = StoreString,
            TryRead = startup.Files.TryReadAllBytes,
            LogProbe = text => ErrorLog.Note(text),
            ChangePalette = bytes => ChangeNativeFortPalette(bytes),
            Construct = (token, name) => NativeBackgroundGifs.Backend.Construct(token, name),
            MessageEvent = (token, code, first, second) => NativeBackgroundGifs.Backend.SetEvent(token, code, first, second),
        };
        var set = new HostRootFactorySet(menu.Tree, text, _nsInfoGlobals, _gameplay, storage, _staticStrings.FileNames(), new() { BaseDevices = baseDevices, Root = rootHooks, Message = messageHooks });
        created = set.Primary;
        _rootFactories = set;
        return set;
    }

    /// <summary>같은 순위 아이콘 자산을 현재 TYPE 프레임에서 읽는다.</summary>
    /// <param name="rank">표시할 순위다.</param>
    private string RankPicture(int rank)
    {
        byte[] output = new byte[256];
        byte[] temporary = new byte[256];
        var hooks = new ChatManagerPrefixHooks
        {
            MinorCount = () => AssetTables.IconFrameCount((byte)'B'),
            MaximumRank = () =>
            {
                int minor = AssetTables.IconFrameCount((byte)'B');
                int major = AssetTables.IconFrameCount((byte)'C');
                return unchecked(minor * major - 1);
            },
            Assertion = line => ErrorLog.Note("NSInfo 랭크 원문 진단 줄: " + line),
        };
        var result = RawChatManagerPrefix.ChatPrefixIcons(output, temporary, rank, hooks);
        int end = result.IndexOf((byte)0);
        return Encoding.Latin1.GetString(end < 0 ? result : result[..end]);
    }

    /// <summary>게임 메뉴가 현재 언어·설정과 같은 실제 랭크 아이콘 자산을 조회하게 한다.</summary>
    /// <param name="hooks">세션과 Gump가 나머지 장치를 연결할 같은 메뉴 장치다.</param>
    /// <remarks>cpppj UberGump::CurrentGameMenuHooks와 RawCampaignSession::BindGameMenus의 표시 경계다. 메뉴를 열거나 세션을 생성하지 않는다.</remarks>
    public void BindNativeGameMenuPresentation(GameMenuGameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        var startup = _startup ?? throw new InvalidOperationException("게임 메뉴의 실제 시작 설정 미연결");
        hooks.Translate = text => TranslateNativeChatText(ExtendedText.DecodeDisplayText(Encoding.Latin1.GetBytes(text)));
        hooks.Config = key => startup.Configuration.GetInt(key);
        hooks.ReadInt = (string key, ref int value) => startup.Configuration.ReadInt(key, ref value);
        hooks.RankPicture = RankPicture;
    }

    /// <summary>게임 메뉴가 같은 Game의 화면·음향·명령·미션 상태를 현재 시점에 조회하게 한다.</summary>
    /// <param name="hooks">세션이 자기 전역을 덧붙일 동일 메뉴 장치다.</param>
    /// <remarks>cpppj UberGump::CurrentGameMenuHooks의 Game 소유 조회다. 메뉴 생성과 입력 분배는 호출자가 맡는다.</remarks>
    public void BindNativeGameMenuOuter(GameMenuGameHooks hooks)
    {
        BindNativeGameMenuPresentation(hooks);
        var startup = _startup ?? throw new InvalidOperationException("게임 메뉴의 실제 시작 설정 미연결");
        hooks.Global = address => GameMenuCommands.GameMenuCommandValue(address) ?? address switch
        {
            0x563e38 => (_mainMenu ?? throw new InvalidOperationException("게임 메뉴의 실제 루트 미연결")).Tree.Create.Entries[0],
            0x531860 or 0x5c78f0 => unchecked((uint)_driver.Screen.Width),
            0x531864 or 0x5c78f4 => unchecked((uint)_driver.Screen.Height),
            0x5c78d4 => _driver.Screen.Flags,
            0x5c7910 => 1u,
            0x5c7b14 => NativeSoundOptionsAvailable ? 1u : 0u,
            0x531900 => unchecked((uint)ClientAudioOptions.Read(startup.Configuration).SoundVolumeStep),
            0x531904 => unchecked((uint)ClientAudioOptions.Read(startup.Configuration).MusicVolumeStep),
            0x55b4b0 => _clientClock.Clock.IsPaused() ? 1u : 0u,
            0x59a8ac => _gameplay.HideBuildings.Value,
            _ => throw new ArgumentOutOfRangeException(nameof(address), "게임 메뉴의 다른 실제 전역 미연결")
        };
        hooks.EditingMission = () => CurrentMissionGuide?.Mode ?? 0u;
        hooks.Demo = () => CurrentMissionGuide?.Gate.Demo ?? 0u;
    }

    /// <summary>같은 TYPE 설명을 번역과 설정 치환으로 만든다. 80BYTE를 넘기면 거부한다.</summary>
    /// <param name="startup">같은 실제 설정 owner다.</param>
    /// <param name="storage">같은 실제 자산 저장소다.</param>
    /// <param name="type">설명할 TYPE 번호다.</param>
    /// <param name="translate">같은 현재 언어 번역이다.</param>
    private static string DescribeType(HostStartupScene startup, RawSurfaceStorage storage, uint type, Func<string, string> translate)
    {
        if (type >= (uint)storage.Types.Count) throw new ArgumentOutOfRangeException(nameof(type), "NSInfo 설명의 실제 TYPE 범위");
        string text = translate(storage.Types[unchecked((int)type)].Description);
        if (text.Length >= 80) throw new ArgumentOutOfRangeException(nameof(type), "메타 제외 TYPE 설명의 실제80BYTE 복사 범위");
        string value = startup.Configuration.SubstituteLocal(text);
        if (value.Length >= 80) throw new ArgumentOutOfRangeException(nameof(type), "메타 제외 TYPE 설명의 실제80BYTE 치환 범위");
        return value;
    }

    /// <summary>메타 자식 종류별로 같은 실제 플레이어와 배틀 본문을 배치한다.</summary>
    private void LayoutMetaChild(HostNsInfoWindows windows, HudNsInfoChild kind, uint token)
    {
        if (kind == HudNsInfoChild.Player) windows.LayoutMetaPlayer(token, _challenge);
        else windows.LayoutMetaBattle(token, _challenge);
    }

    /// <summary>원문 글꼴 바이트에 끝 NUL을 덧붙인다.</summary>
    // 한글·가나 번역문은 글꼴 바이트로 바꾼다. 한국어 메타의 "Sort Game Options By"·"Exclude which unit:" 제목과 제외 유닛 이름이 "??"이던 결함(2026-12-24 DN 2.445). 이미 표시 바이트인 글은 그대로다.
    private static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(HostSaveFortDialog.DisplayLatin1(text) + '\0');

    /// <summary>현재 포인터의 논리 화면 좌표다. 메뉴를 붙일 자리에 쓴다. 2026-12-23 RU-3a에서 추가했다.</summary>
    private ScreenPoint LogicalPointer()
    {
        InputEvent pointer = Poll(0xffff);
        return new ScreenPoint(pointer.X, pointer.Y);
    }

    /// <summary>작성 중인 controlled 메뉴를 현재 포인터 자리의 루트 팝업으로 붙인다.</summary>
    /// <param name="menu">같은 Gump 트리를 가진 메인 메뉴다.</param>
    /// <param name="menus">메뉴 작성 장치다.</param>
    /// <remarks>cpppj <c>RawMenuControls.cpp</c>의 NSInfo <c>attachMenu</c>와 같다. 2026-12-23 RU-3a에서 추가했다.
    /// 그전에는 작성만 하고 붙이지 않아 정렬·참가자 정보 메뉴가 화면에 나오지 않았다.</remarks>
    private void AttachNativeMetaMenu(HostMainMenu menu, HostHtmlMenus menus)
    {
        ScreenPoint point = LogicalPointer();
        // cpppj attachMenu처럼 부착한 현재 메뉴를 팝업으로 기록한다(원문은 스택 검사를 하지 않는다). 2026-12-24 DN 2.416에서 팝업 기록을 더했다.
        uint current = menus.Menu.Current();
        menus.Menu.AttachCurrent(point.X, point.Y, menu.Tree.Create.Entries[0]);
        menus.AdoptPopup(current, () => _menuDirty = true, checkStack: false);
    }

    /// <summary>메타 참가자 메뉴를 같은 NSInfo 장치(메뉴 루트·바깥 전역 읽기·번역)로 여는 위임이다. NSInfo 루트 공장이 설치하며 없으면 0 상태다.</summary>
    /// <remarks>사용법은 메타 지도 객체 입력의 참가자 갈래에서 부른다. 2026-12-24 DN 2.416에서 cpppj BindMetaObjectInput의 playerMenu 결선용으로 추가했다.</remarks>
    private Action<uint, ScreenPoint>? _nativeMetaParticipantMenu;

    /// <summary>전투 방에서 누른 참가자의 메뉴를 그 객체 곁에 연다.</summary>
    /// <remarks>cpppj <c>RawMenuControls::OpenMetaParticipant</c>와 같은 장치를 공급한다. 2026-12-23 RU-3a에서 추가했다.</remarks>
    private void OpenNativeMetaParticipantMenu(HostMainMenu menu, HostHtmlMenus menus, Func<uint, uint> read, Func<string, string> translate,
        uint participant, ScreenPoint point)
    {
        // cpppj BuildMetaPlayerMenu처럼 기존 controlled 스택이 없어야 하고, 부착한 메뉴를 팝업으로 기록한다. 2026-12-24 DN 2.416에서 추가했다.
        if (menus.State.Index != 0) throw new InvalidOperationException("메타 참가자 메뉴의 기존 controlled 스택 잔류");
        uint opened = 0;
        NativeMetaPlayerMenu.Open(_challenge.Participant(participant).Span, point.X, point.Y, new NativeMetaPlayerMenuHooks
        {
            Subscriber = () => _subscriberGlobals.MySubscriber.Value,
            Root = () => menu.Tree.Create.Entries[0],
            Command = read,
            Translate = translate,
            BeginFancy = () => menus.Widgets.BeginFancy(),
            Title = title => menus.Controls.AddTitle(Bytes(title)),
            Item = (text, command, parameter) => menus.Controls.AddText(Bytes(text), command, parameter, true, true, false),
            AttachCurrentObject = (target, x, y) => { opened = menus.Menu.Current(); menus.Menu.AttachObjectCurrent(target, x, y); },
            PlayerMenu = BuildNativePlayerMenu,
            AttachObject = (token, target, x, y, parent, mode) => { menus.Widgets.AttachObject(token, target, x, y, parent, mode); opened = token; },
        });
        if (menus.State.Index != 0) throw new InvalidOperationException("메타 참가자 메뉴 부착 뒤 controlled 스택 잔류");
        menus.AdoptPopup(opened, () => _menuDirty = true);
    }

    /// <summary>참가자를 나타내는 월드 객체로 카메라를 옮긴다. 객체가 없으면 그대로 둔다. 2026-12-23 RU-3a에서 추가했다.</summary>
    /// <param name="sid">참가자 기록의 객체 번호다.</param>
    private void CenterNativeMenuObject(uint sid)
    {
        if (sid == 0) return;
        HostSession session = _missionSession ?? throw new InvalidOperationException("중앙 카메라의 실제 Session 없음");
        session.CenterMenuObject(sid, _driver.Screen.Width, _driver.Screen.Height, () => CommitNativeGameMenuCamera(session));
    }

    /// <summary>전투 정보의 정렬·옵션·제외·제거 메뉴가 쓰는 작성 장치다.</summary>
    /// <remarks>cpppj <c>RawMenuControls::NsBattleMenuHooks</c>와 같은 장치다. 정렬 메뉴만 있던 것을 2026-12-23 RU-3a에서 넓혔다.</remarks>
    private NativeBattleInfoMenuHooks BattleMenuHooks(HostMainMenu menu, HostHtmlMenus menus, RawSurfaceStorage storage,
        Func<uint, uint> read, Func<string, string> translate)
    {
        // 전투 옵션 선택지의 글자와 원본 주소를 묶어 돌려준다.
        BattleOptionMenuText Choice(int index, uint selected) => new(
            BattleOptionTexts.BattleOptionChoiceText(unchecked((uint)index), selected, translate),
            BattleOptionTexts.BattleOptionChoiceAddress(unchecked((uint)index), selected));
        var definitions = (storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("전투 정보 메뉴의 실제 TYPE 정의 없음")).Definitions;
        Func<uint, string> mana = AiTypeRequiredEnergy.BindAiTypeRequiredEnergy(storage.Types, definitions);
        var hooks = new NativeBattleInfoMenuHooks
        {
            BeginFancy = () => menus.Widgets.BeginFancy(),
            BeginVertical = () => menus.Widgets.BeginVertical(0),
            Title = title => menus.Controls.AddTitle(Bytes(title)),
            Read = read,
            Item = (text, command, parameter, enabled) => menus.Controls.AddText(Bytes(text), command, parameter, true, enabled, false),
            Attach = () => AttachNativeMetaMenu(menu, menus),
            Translate = translate,
            Choice = Choice,
            Value = (options, index) => Choice(index, options.Span[index]),
            Take = () => menus.Menu.TakeCurrent(),
            Submenu = (label, child) => menus.Controls.AddSubmenu(Bytes(label), child),
            TypeCount = () => storage.Types.Count,
            Type = type => storage.Types[unchecked((int)type)],
            Types = () => storage.Types,
            // 편집 중인 방 옵션이 아니라 현재 전역 87바이트를 읽는다.
            GloballyExcluded = type => BattleOptionMutations.BattleTypeExcluded(_gameplay.BattleOptions, type) != 0,
            Knowledge = type => new KnowledgeRecord
            {
                Type = type, Available = true, Mana = mana(type), Description = DescribeType(_startup!, storage, type, translate),
                InProduction = _missionSession?.IsTypeInProduction(type) ?? false,
            },
            Description = type => DescribeType(_startup!, storage, type, translate),
        };
        return hooks;
    }

    /// <summary>메타 서버 연결(TCP 11)로 패킷 하나를 보낸다. NSInfo의 상태(1fh)·자료(67h) 송신이 쓴다.</summary>
    /// <param name="packet">머리를 갖춘 패킷이다. 송신 관찰기가 길이를 확정할 수 있어 쓰기 가능한 기억 영역을 넘긴다.</param>
    /// <returns>송신 관문을 통과하면 참이다.</returns>
    /// <remarks>2026-12-20 2.343에서 추가했다.</remarks>
    private bool SendNativeMetaPacket(Memory<byte> packet) =>
        _connections.Registry.SendMutableNative(11, packet, _gameplay.PlayerRecords.Records, _surfaceGlobals.Storage.AssertDisplay);
}
