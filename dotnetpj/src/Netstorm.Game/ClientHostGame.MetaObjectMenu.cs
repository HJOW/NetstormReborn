// 메타 객체 메뉴 열기를 실제 Game 장치에 연결한다.
using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// 실제 메타 Session의 객체 메뉴 본체다. 2026-12-08 H-1f3a3c1e1에서 추가했다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 실제 메타 Session의 객체 메뉴를 열고 오른쪽 제목에 기본 이름을 잇는다.</summary>
    /// <param name="session">같은 실제 메타 Session이다.</param>
    /// <param name="sid">열 대상 객체 SID다.</param>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <remarks>사용법은 메타 우클릭·챌린지 분배에서 유효 객체를 골랐을 때 호출한다. 원문 `ClientMetaObjectInput.cpp:19~40`의 장치 조립(`BindMetaObjectInput`+`typeName`+`helpWord`+`command`+`descriptionParameter`+`translate`+`project`+`frameZero`+`query`+`queue`+`assertion`)과 VT 라우팅(`RawObjectMenuSlots`→0x4789b0 객체·0x479390 구역)을 같은 DN 장치에 연결한다. `typeName`(49af80)은 DN-CP1456-1b로 1a 조회(`HostSession.ObjectBaseName`)를 공급해 전투 Load/AI/Factory 없이 현재 언어·설정·80BYTE 경계를 지킨다.</remarks>
    /// <returns>메뉴를 열었거나 입력을 받았으면 참이다. 참이면 부르는 쪽이 여는 소리를 낸다(2026-12-27 DN 2.486).</returns>
    public bool OpenNativeMetaObject(HostSession session, uint sid, InputEvent evt)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (sid > ushort.MaxValue || sid >= (uint)session.Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "메타 객체 입력의 현재 SID 물리 범위");
        RawSurfaceStorage storage = _surfaceGlobals.Storage;
        if (!ReferenceEquals(session.Pool, storage.Pool)) throw new ArgumentException("메타 객체 메뉴의 실제 Session/물리 Pool 불일치");
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("메타 객체 메뉴의 실제 시작 장치 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("메타 객체 메뉴의 실제 메뉴 없음");
        HostMenuInput menuInput = _menuInput ?? throw new InvalidOperationException("메타 객체 메뉴의 실제 메뉴 입력 없음");
        ReadOnlySpan<byte> raw = session.Pool.Slot(unchecked((int)sid));
        uint vtable = BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(0, 4));
        uint open = RawMetaObjectMenuSlots.OpenForVtable(vtable);
        // 원문 바이트 NUL 종료 좁은 바이트를 그대로 둔다.
        // 글자는 한글·가나를 표시 바이트로 바꾸는 공용 Bytes(RootFactories)를 쓴다. 여기 있던 Latin1 변환은 한글을 ?로 만들었다. 2026-12-27 2.485
        string Translate(string key)
        {
            byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + (startup.Configuration.Configuration.Get("currentLanguage") ?? "english"));
            XlatTable? table = bytes is null ? null : XlatTable.FromFileBytes(bytes);
            return table?.Translate(key) ?? key;
        }
        var hooks = new NativeMetaObjectInputHooks
        {
            // 참가자 섬·구역 표식은 cpppj BindMetaObjectInput처럼 참가자 메뉴(OpenMetaParticipant)로 연다. 2026-12-24 DN 2.416에서 미연결 예외를 결선했다.
            PlayerMenu = (participant, point) => (_nativeMetaParticipantMenu ?? throw new InvalidOperationException("메타 참가자 메뉴의 실제 NSInfo 장치 없음"))(participant, point),
            Begin = () => menus.Widgets.BeginFancy(),
            TypeName = () => session.ObjectBaseName(checked((int)sid)),
            Title = title => menus.Controls.AddTitle(Bytes(title)),
            HelpWord = () => _localState.HelpWord.Value,
            Command = address => NativeMetaObjectInput.CommandValue(address) ?? throw new InvalidOperationException("메타 객체 입력의 실제 명령 주소 미등록"),
            Item = (text, command, parameter) => menus.Controls.AddText(Bytes(text), command, parameter, true, true, false),
            DescriptionParameter = battle => 0x80000000u | (battle * 0x124u + 0x101u),
            Translate = Translate,
            // cpppj hooks.reference처럼 대상 객체로 부착해 controlled 스택을 반납하고 팝업을 기록한다. 2026-12-24 DN 2.416에서 Widgets.Attach(스택 잔류·팝업 없음)를 고쳤다.
            Reference = (target, point) => { uint token = menus.Menu.Current(); menus.Menu.AttachObjectCurrent(target, point.X, point.Y); menus.AdoptPopup(token, () => _menuDirty = true); },
            Project = (x, y) => RawCameraView.Project(session.Gameplay.Camera.Snapshot, x, y),
            FrameZero = type =>
            {
                if (type >= (uint)storage.Types.Count || type >= (uint)storage.Shapes.Count) throw new ArgumentOutOfRangeException(nameof(type), "메타 입력 frame0의 실제 TYPE 범위");
                SquidDisplayShape shape = storage.Shapes[unchecked((int)type)];
                if (!shape.Loaded || shape.Frames.Count == 0) throw new InvalidOperationException("메타 입력 frame0의 실제 SHP 미연결");
                SquidDisplayFrame header = shape.Frames[0];
                return [header.Width, header.Height, header.HotspotX, header.HotspotY];
            },
            Query = query => menuInput.ShowTell(query),
            Queue = (command, first, second) => _driver.Input.PushCommand(command, unchecked((int)first), unchecked((int)second)),
            Assertion = (expression, file, line) => storage.AssertDisplay(expression, file, line),
        };
        var globals = new NativeMetaObjectInputGlobals { Challenge = _challenge, LocalOwner = session.MissionPlayer.BattleOwner };
        if (open == 0x479390u)
        {
            return NativeMetaObjectInput.InputNativeMetaZoneObject(sid, raw.ToArray(), evt, _localState.MetaZoneRecords, hooks);
        }
        if (open != 0x4789b0u) throw new InvalidOperationException("실제 메타 객체+ac의 원문 입력 미등록");
        return NativeMetaObjectInput.InputNativeMetaObject(sid, raw.ToArray(), evt, globals, hooks);
    }

    /// <summary>같은 실제 메타 Session의 빈 바다 항해 메뉴를 연다.</summary>
    /// <param name="parameter">역투영·포장한 항해 위치 값이다.</param>
    /// <param name="evt">이번 입력 사건이다.</param>
    /// <remarks>사용법은 메타 우클릭 빈 곳·챌린지 빈 바다 분배에서 전투 중이 아닐 때 호출한다. 원문 `RawMenuControls::OpenMetaSailMenu`(BeginFancy→제목→행→가운데 부착→popup·changed)를 같은 DN 메뉴 장치에 연결한다. 근거: cpppj `client/RawMenuControls.cpp:1029~1033`·`client/ClientMetaPointerInput.cpp:86`이다. 2026-12-08 H-1f3a3c1e2에서 추가했다.</remarks>
    public void OpenNativeMetaSail(uint parameter, InputEvent evt)
    {
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("메타 항해 메뉴의 실제 시작 장치 없음");
        HostHtmlMenus menus = _htmlMenus ?? throw new InvalidOperationException("메타 항해 메뉴의 실제 메뉴 없음");
        // 글자는 한글·가나를 표시 바이트로 바꾸는 공용 Bytes(RootFactories)를 쓴다. 여기 있던 Latin1 변환은 한글을 ?로 만들었다. 2026-12-27 2.485
        string Translate(string key)
        {
            byte[]? bytes = startup.Files.TryReadAllBytes("d/xlat." + (startup.Configuration.Configuration.Get("currentLanguage") ?? "english"));
            XlatTable? table = bytes is null ? null : XlatTable.FromFileBytes(bytes);
            return table?.Translate(key) ?? key;
        }
        menus.Widgets.BeginFancy();
        menus.Controls.AddTitle(Bytes(Translate("Battle Island\n")));
        menus.Controls.AddText(Bytes(Translate("Sail to here")), 0x0200006cu, parameter, true, true, false);
        uint token = menus.Menu.Current();
        var node = menus.Tree.Node(token) as MenuGumpNode ?? throw new InvalidOperationException("메타 항해 메뉴의 실제 current 없음");
        int x = RawCameraView.FtolLow((double)evt.X - (double)node.BaseWidth * 0.5);
        int y = RawCameraView.FtolLow((double)evt.Y - (double)node.BaseHeight * 0.5);
        // cpppj처럼 객체0 부착으로 controlled 스택을 반납하고 팝업으로 기록한다. 2026-12-24 DN 2.416에서 Widgets.Attach(스택 잔류·팝업 없음 → ESC 때 게임 메뉴 열기 예외)를 고쳤다.
        menus.Menu.AttachObjectCurrent(0, x, y);
        menus.AdoptPopup(token, () => _menuDirty = true);
    }
}
