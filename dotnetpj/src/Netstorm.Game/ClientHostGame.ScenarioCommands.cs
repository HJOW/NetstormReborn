using Netstorm.Client.Input;
using Netstorm.Client.Menu;

// 대본·콘솔의 월드 명령을 현재 미션·편집 세션에 전달한다.
namespace Netstorm.Client.Host;

/// <summary>사용자 제작 미션이 본문에서 부르는 명령의 제품 결선이다.</summary>
/// <remarks>2026-12-25 DN 2.462에서 추가했다. 근거: cpppj UberGump.cpp 1820~1890행의 일반 입력 분배다.</remarks>
public sealed partial class ClientHostGame
{
    /// <summary>모든 다리의 품질을 바꾸는 명령이다.</summary>
    private const uint SetAllBridgeCommand = 0x020000d6u;

    /// <summary>편집 메뉴의 다리 품질 세 명령 가운데 첫 번호다. 0=금 감, 1=보통, 2=단단함 순서로 이어진다.</summary>
    private const uint BridgeQualityCommand = 0x02000125u;

    /// <summary>묻힌 보물을 드러내는 명령이다.</summary>
    private const uint DigUpCommand = 0x0200002du;

    /// <summary>이름으로 소리를 한 번 내는 명령이다.</summary>
    private const uint PlaySoundCommand = 0x0200009au;

    /// <summary>주문 폭탄을 터뜨리는 객체 명령이다. 원문처럼 가상 입력만 부르고 결과는 쓰지 않는다.</summary>
    private const uint DetonateBombCommand = 0x03000074u;

    /// <summary>월드 명령 하나를 현재 세션에서 실행한다. 실패는 기록하고 게임을 계속한다.</summary>
    /// <param name="input">일반 Gump가 소비하지 않은 현재 입력이다. y가 숫자 인자나 문자열 토큰이다.</param>
    /// <returns>이 분배가 맡는 명령이면 참이다.</returns>
    private bool DispatchNativeScenarioWorldCommand(InputEvent input)
    {
        uint code = input.Code & 0x03ffffffu;
        bool quality = code is >= BridgeQualityCommand and <= BridgeQualityCommand + 2;
        if (!(quality || code is SetAllBridgeCommand or DigUpCommand or PlaySoundCommand or DetonateBombCommand
            or KnowledgeMenuScript.CheatAllTechnologyCommand or ObjectOwnerCommands.SetObjectOwnerCommand or AddRandomInput.AddRandomCommand
            or CreateAtInput.CreateAtCommand or GameMenuCommands.DestroyAtCommand
            || ScenarioEffectInput.IsScenarioEffectCommand(code) || ScenarioObjectInput.IsScenarioObjectCommand(code))) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        // 대본 인자 토큰을 문자열로 바꾼다.
        string Text() => (_menuInput ?? throw new InvalidOperationException("대본 인자의 실제 문자열 고리 미연결")).ScriptStrings.Resolve(unchecked((uint)input.Y));
        try
        {
            // 소리는 월드가 없어도 낸다.
            if (code == PlaySoundCommand) { _missionAudio?.PlayGlobal(Text()); return true; }
            HostSession? session = _missionSession;
            if (_nativeLoadingActive || !NativeGameMenuSessionReady(session) || session!.OwnerMode.Challenge)
            {
                ErrorLog.Note($"월드가 준비되지 않아 대본 명령을 건너뜀: 0x{code:x8}");
                return true;
            }

            RunNativeScenarioWorldCommand(session, input, code, Text);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // 사용자 제작 대본의 잘못된 인자 하나로 게임을 끝내지 않는다.
            ErrorLog.Note($"대본 명령 0x{code:x8}(y={input.Y}) 실패: {error.Message}");
        }

        return true;
    }

    /// <summary>준비된 세션에서 명령별 본체를 부른다.</summary>
    /// <param name="session">현재 미션·편집 세션이다.</param>
    /// <param name="input">누름 사건이다.</param>
    /// <param name="code">플래그를 뺀 명령 번호다.</param>
    /// <param name="text">문자열 인자를 읽는 장치다. 숫자로 시작하는 인자는 y에 이미 들어 있다.</param>
    private void RunNativeScenarioWorldCommand(HostSession session, InputEvent input, uint code, Func<string> text)
    {
        uint value = unchecked((uint)input.Y); int target = unchecked((ushort)value);
        bool editor = _gameplay.World.Editor != 0, mission = _gameplay.World.MissionPost;
        Func<string, int> findType = AssetTables.TypeTable.Find;
        if (AddRandomInput.DispatchAddRandomInput(input, editor, mission, _ => findType(text()),
            (type, quantity) => _ = session.AddRandomWorldObjects(_surfaceGlobals, type, quantity, ErrorLog.Note))) return;
        if (CreateAtInput.DispatchCreateAtInput(input, editor, mission, _ => session.CreateWorldObjectAt(text(), findType))) return;
        if (code == GameMenuCommands.DestroyAtCommand) { if (editor || mission) session.DestroyWorldObjectsAt(text(), findType); return; }
        if (code == KnowledgeMenuScript.CheatAllTechnologyCommand)
        {
            // 원문처럼 첫 인자(x)를 쓴다. 대본 입력은 x와 y에 같은 값을 넣는다.
            session.GiveThemeTechnology(input.X); _menuDirty = true;
            return;
        }
        if (code == ObjectOwnerCommands.SetObjectOwnerCommand)
        {
            uint revision = 0;
            _ = ObjectOwnerCommands.DispatchObjectOwner(input, ref revision, new()
            {
                Editor = () => _gameplay.World.Editor, MissionPost = () => _gameplay.World.MissionPost ? 1u : 0u,
                Selected = () => _gameplay.Selection.Selected.Value, Owner = session.AssignWorldObjectOwner, Follow = session.FollowObjectOwner,
            });
            _menuDirty = true;
            return;
        }
        if (code == SetAllBridgeCommand) { session.SetAllBridgeQuality(value); return; }
        if (code is >= BridgeQualityCommand and <= BridgeQualityCommand + 2) { session.SetBridgeQuality(value, code - BridgeQualityCommand); return; }
        if (ScenarioEffectInput.DispatchScenarioEffectInput(input, new()
        {
            Smoke = (parent, x, y) => session.StartWorldSmoke(unchecked((ushort)parent), x, y),
            Width = () => _driver.Screen.Width, Technology = session.PlayerWorld.CurrentTechnology,
            Lightning = (parent, from, to, life) => _ = session.AddWorldScreenBolt(unchecked((ushort)parent), (from[0], from[1]), (to[0], to[1]), life),
        })) return;
        // 남은 명령은 모두 객체 하나를 가리킨다. 없는 번호는 건너뛴다.
        if (!session.HasLiveWorldObject(target)) return;
        if (code == DigUpCommand) { _ = session.WorldGemReward.Reveal(target); return; }
        _ = session.CommandWorldObject(target, input.Code);
    }
}
