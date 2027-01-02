// 모드에 줄 값 사본을 검사하고, 모드가 낸 명령을 원래 입력 큐에 넣는다. 모드는 큐나 게임 객체를 직접 받지 않는다.
using System.Text;
using Netstorm.Client.Input;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ModBoundaryException, ModPointer, ModInputResult 등 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>모드와 주고받는 값이 계약과 다르다는 오류다. 받은 쪽은 그 모드만 끈다. 공통 코드는 <c>invalidArgument</c>다.</summary>
/// <param name="message">어긋난 항목이다.</param>
public sealed class ModBoundaryException(string message) : Exception(message);

/// <summary>다음 명령에 쓸 커서 위치다. 운영체제 커서를 움직이지 않는다.</summary>
/// <param name="X">논리 X다.</param><param name="Y">논리 Y다.</param>
public readonly record struct ModPointer(int X, int Y);

/// <summary>입력 단계의 결과다. <c>queued</c>는 큐에 들어갔다는 뜻이며 건설·생산의 성공을 뜻하지 않는다.</summary>
/// <param name="Results">요청 순서를 지킨 결과 목록이다.</param><param name="Pointer">성공한 마지막 클릭 위치다. 없으면 null이다.</param>
public readonly record struct ModInputResult(ModJson Results, ModPointer? Pointer);

/// <summary>
/// 모드 경계의 검사와 변환이다. 사용 순서: 게임 값을 <see cref="ValidateSnapshot"/>으로 확인해 모드에 주고,
/// 모드 출력은 원래 입력을 처리하기 직전에 <see cref="Queue"/>로 넣는다.
/// </summary>
/// <remarks>2026-12-25 MOD-4b(2.455)에서 cpppj <c>client/ModInputBoundary</c>와 <c>ModStormPower.h</c>를 옮겼다.</remarks>
public static class ModInputBoundary
{
    /// <summary>JS가 정확히 나타내는 가장 큰 정수다. 사건 번호의 상한이다.</summary>
    private const double MaxSafeInteger = 9007199254740991;

    /// <summary>조건이 틀리면 게임을 바꾸기 전에 멈춘다.</summary>
    /// <param name="value">참이어야 하는 조건이다.</param><param name="message">오류 설명이다.</param>
    private static void Require(bool value, string message) { if (!value) throw new ModBoundaryException(message); }
    /// <summary>객체의 필드 이름이 정확히 일치하는지 본다.</summary>
    /// <param name="value">확인할 객체다.</param><param name="names">허용하면서 필수인 이름이다.</param>
    private static void Fields(ModJson value, params ReadOnlySpan<string> names)
    {
        Require(value.IsObject && value.Members.Count == names.Length, "모드 객체 필드 개수 오류");
        // 빠진 이름이 없으면 개수가 같으므로 모르는 이름도 없다.
        foreach (string name in names) Require(value.Has(name), "모드 객체 필드 누락");
    }
    /// <summary>범위 안의 정수인지다. JS <c>Number.isInteger</c>와 같다.</summary>
    /// <param name="value">확인할 값이다.</param><param name="minimum">최소다.</param><param name="maximum">최대다.</param>
    private static bool Integer(ModJson value, double minimum, double maximum)
    {
        double number = value.AsDouble();
        return value.IsNumber && double.IsFinite(number) && Math.Truncate(number) == number && number >= minimum && number <= maximum;
    }
    /// <summary>공개 미션 번호 <c>session-N</c>의 형식인지다. 게임 내부 번호는 받지 않는다.</summary>
    /// <param name="value">확인할 값이다.</param>
    private static bool SessionId(ModJson value)
    {
        string text = value.AsString();
        return value.IsString && text.Length is > 8 and <= 32 && text.StartsWith("session-", StringComparison.Ordinal) && text[8] != '0' && text.AsSpan(8).IndexOfAnyExceptInRange('0', '9') < 0;
    }
    /// <summary>직렬화한 크기가 메시지 한도 안인지 본다.</summary>
    /// <param name="value">보낼 값이다.</param>
    private static void MessageSize(ModJson value) => Require(Encoding.UTF8.GetByteCount(value.Dump()) <= ModContract.MaxMessageBytes, "모드 메시지 바이트 한도 초과");
    /// <summary>공개 키 이름을 원래 글자·가상 키 코드로 바꾼다.</summary>
    /// <param name="key">검사를 통과한 이름이다.</param>
    private static uint KeyCode(string key) => key switch { "ArrowLeft" => 0x250000, "ArrowRight" => 0x270000, "ArrowUp" => 0x260000, "ArrowDown" => 0x280000, _ => key[0] };

    /// <summary>모드에 보일 스톰 파워다. 음수는 0, 소수는 버리고 32비트 최대에서 멈춘다. 실제 지갑은 바꾸지 않는다.</summary>
    /// <param name="value">게임의 실제 값이다.</param>
    /// <exception cref="ModBoundaryException">무한대나 NaN이다. 게임 쪽 오류이므로 0으로 숨기지 않는다.</exception>
    /// <remarks>2026-12-25 DN-MODSP-1(cpppj CP1462)에서 추가했다.</remarks>
    public static uint PublicStormPower(double value)
    {
        Require(double.IsFinite(value), "실제 Player SP의 비유한 값 오류");
        return value <= 0 ? 0 : value >= uint.MaxValue ? uint.MaxValue : (uint)value;
    }

    /// <summary>조회 사본의 필드·범위·순서를 확인하고 독립된 사본을 돌려준다.</summary>
    /// <param name="snapshot"><c>{state, players, selection}</c>이다.</param>
    /// <exception cref="ModBoundaryException">계약과 다르다.</exception>
    public static ModJson ValidateSnapshot(ModJson snapshot)
    {
        Fields(snapshot, "state", "players", "selection");
        ModJson state = snapshot["state"], session = state["sessionId"], mission = state["mission"], seconds = state["gameSeconds"], owner = state["localOwner"];
        Fields(state, "sessionId", "mission", "gameSeconds", "localOwner", "paused", "logicalSize", "mapRect");
        Require(session.IsNull || SessionId(session), "모드 미션 식별자 오류");
        Require(mission.IsNull || mission.IsString && mission.AsString().Length <= 128, "모드 미션 이름 오류");
        Require(seconds.IsNumber && double.IsFinite(seconds.AsDouble()) && seconds.AsDouble() >= 0 && state["paused"].IsBool, "모드 게임 시각/정지 오류");
        Require(owner.IsNull || Integer(owner, 1, 8), "모드 로컬 소유자 오류");
        if (session.IsNull) Require(mission.IsNull && seconds.AsDouble() == 0 && owner.IsNull, "미션 없는 상태 필드 오류");
        else Require(mission.IsString && mission.AsString().Length != 0, "모드 미션 이름 누락");
        ModJson size = state["logicalSize"], rect = state["mapRect"];
        Fields(size, "width", "height"); Fields(rect, "left", "top", "right", "bottom");
        Require(Integer(size["width"], 1, 16384) && Integer(size["height"], 1, 16384), "모드 논리 화면 크기 오류");
        Require(Integer(rect["left"], 0, size["width"].AsDouble() - 1) && Integer(rect["top"], 0, size["height"].AsDouble() - 1)
            && Integer(rect["right"], rect["left"].AsDouble() + 1, size["width"].AsDouble()) && Integer(rect["bottom"], rect["top"].AsDouble() + 1, size["height"].AsDouble()), "모드 지도 영역 오류");
        ModJson players = snapshot["players"], selection = snapshot["selection"];
        Require(players.IsArray && players.Items.Count <= 8, "모드 플레이어 목록 오류");
        long previousOwner = 0;
        // 참가자는 번호가 커지는 순서이고 동맹에는 자기 자신이 없어야 한다.
        foreach (ModJson player in players.Items)
        {
            Fields(player, "owner", "stormPower", "allies");
            Require(Integer(player["owner"], previousOwner + 1, 8) && Integer(player["stormPower"], 0, uint.MaxValue), "모드 플레이어 번호/자원 오류");
            previousOwner = player["owner"].AsInt();
            Require(player["allies"].IsArray && player["allies"].Items.Count <= 7, "모드 동맹 목록 오류");
            long previousAlly = 0;
            // 중복과 순서 뒤집힘을 거절한다.
            foreach (ModJson ally in player["allies"].Items)
            {
                Require(Integer(ally, previousAlly + 1, 8) && ally.AsInt() != previousOwner, "모드 동맹 번호 오류");
                previousAlly = ally.AsInt();
            }
        }
        if (!selection.IsNull)
        {
            Fields(selection, "typeId", "owner", "health");
            Require(Integer(selection["typeId"], 0, 255) && Integer(selection["owner"], 0, 8) && Integer(selection["health"], 0, uint.MaxValue), "모드 대표 선택 오류");
        }
        if (session.IsNull) Require(players.Items.Count == 0 && selection.IsNull, "미션 없는 목록 오류");
        MessageSize(snapshot);
        return snapshot.Clone();
    }

    /// <summary>미션이 없을 때의 조회 사본이다. 화면 크기만 실제 값이다.</summary>
    /// <param name="width">논리 폭이다.</param><param name="height">논리 높이다.</param>
    public static ModJson EmptySnapshot(int width = 1, int height = 1) => ValidateSnapshot(ModJson.Object()
        .Set("state", ModJson.Object().Set("sessionId", new ModJson()).Set("mission", new ModJson()).Set("gameSeconds", 0).Set("localOwner", new ModJson()).Set("paused", false)
            .Set("logicalSize", ModJson.Object().Set("width", width).Set("height", height))
            .Set("mapRect", ModJson.Object().Set("left", 0).Set("top", 0).Set("right", width).Set("bottom", height)))
        .Set("players", ModJson.Array()).Set("selection", new ModJson()));

    /// <summary>모드 출력의 명령과 로그를 모두 먼저 확인한다. 뒤쪽 명령이 틀리면 앞쪽 명령도 실행하지 않는다.</summary>
    /// <param name="output"><c>{eventSequence, commands, logs}</c>다.</param><param name="eventSequence">보낸 사건 번호다. 등록은 0이다.</param><param name="sessionId">현재 미션 번호다.</param>
    public static ModJson ValidateOutput(ModJson output, long eventSequence, string sessionId)
    {
        Fields(output, "eventSequence", "commands", "logs");
        ModJson commands = output["commands"], logs = output["logs"];
        Require(eventSequence is >= 0 and <= (long)MaxSafeInteger && Integer(output["eventSequence"], 0, MaxSafeInteger) && output["eventSequence"].AsInt() == eventSequence, "모드 출력 사건 번호 불일치");
        Require(commands.IsArray && commands.Items.Count <= ModContract.MaxCommandsPerEvent && logs.IsArray && logs.Items.Count <= ModContract.MaxLogsPerEvent, "모드 출력 개수 한도");
        if (eventSequence == 0) Require(commands.Items.Count == 0, "모드 등록 중 명령 금지");
        // 번호는 1부터 빈틈없이 이어져야 한다.
        for (int index = 0; index < commands.Items.Count; index++)
        {
            ModJson command = commands.Items[index], args = command["args"], modifiers = args["modifiers"];
            Fields(command, "commandId", "sessionId", "name", "args");
            Require(Integer(command["commandId"], index + 1, index + 1) && command["sessionId"].IsString && command["sessionId"].AsString() == sessionId, "모드 명령 번호/미션 불일치");
            string name = command["name"].AsString();
            Require(name is "click" or "pressKey", "공개하지 않은 원본 명령");
            if (name == "click") Fields(args, "x", "y", "button", "modifiers"); else Fields(args, "key", "modifiers");
            Fields(modifiers, "shift", "control");
            Require(modifiers["shift"].IsBool && modifiers["control"].IsBool, "모드 보조 키 형식 오류");
            if (name == "click") Require(Integer(args["x"], 0, 16383) && Integer(args["y"], 0, 16383) && args["button"].AsString() is "left" or "right", "모드 클릭 인수 오류");
            else Require(args["key"].IsString && ModContract.KeyNames.Contains(args["key"].AsString()), "모드 키 요청 오류");
        }
        // 로그도 호스트에서 다시 확인한다. 길이는 JS와 같은 UTF-16 단위다.
        foreach (ModJson log in logs.Items)
        {
            Fields(log, "level", "text");
            Require(log["level"].AsString() is "info" or "warn" or "error" && log["text"].IsString && log["text"].AsString().Length <= ModContract.MaxLogCharacters, "모드 로그 형식/길이 오류");
        }
        MessageSize(output);
        return output.Clone();
    }

    /// <summary>
    /// 명령을 누름·뗌 한 쌍으로 큐 끝에 넣는다. 한 쌍이 들어갈 자리가 없으면 그 명령은 넣지 않고 거절한다.
    /// 사람 입력을 모두 넣은 뒤, 원래 입력 처리가 큐를 읽기 직전에 부른다.
    /// </summary>
    /// <param name="input">모드 출력이다.</param><param name="eventSequence">그 출력의 사건 번호다.</param><param name="sessionId">요청할 때의 미션 번호다.</param>
    /// <param name="currentSnapshot">지금 다시 만든 조회 사본이다.</param><param name="queue">원래 입력 큐다.</param>
    /// <param name="blocked">창·메뉴·채팅이 입력을 받는 중인지다.</param><param name="pointer">키 명령에 붙일 커서 위치다.</param>
    public static ModInputResult Queue(ModJson input, long eventSequence, string sessionId, ModJson currentSnapshot, InputQueue queue, bool blocked = false, ModPointer pointer = default)
    {
        ArgumentNullException.ThrowIfNull(queue);
        ModJson output = ValidateOutput(input, eventSequence, sessionId), state = ValidateSnapshot(currentSnapshot)["state"], results = ModJson.Array();
        ModPointer? clicked = null;
        // 앞에서 받아들인 명령은 뒤의 명령이 거절돼도 되돌리지 않는다.
        foreach (ModJson command in output["commands"].Items)
        {
            ModJson args = command["args"];
            bool click = command["name"].AsString() == "click";
            string? error = state["sessionId"].IsNull ? "noSession"
                : state["sessionId"].AsString() != command["sessionId"].AsString() ? "staleSession"
                : blocked || state["paused"].AsBool() ? "inputBlocked"
                : click && (args["x"].AsInt() >= state["logicalSize"]["width"].AsInt() || args["y"].AsInt() >= state["logicalSize"]["height"].AsInt()) ? "invalidArgument" : null;
            if (error is null)
            {
                uint code = (args["modifiers"]["shift"].AsBool() ? InputCode.Shift : 0) | (args["modifiers"]["control"].AsBool() ? InputCode.Control : 0)
                    | (click ? args["button"].AsString() == "left" ? InputCode.LeftButton : InputCode.RightButton : KeyCode(args["key"].AsString()));
                ModPointer target = click ? new((int)args["x"].AsInt(), (int)args["y"].AsInt()) : pointer;
                if (!queue.TryPushBatch([new(code, target.X, target.Y), new(code | InputCode.Release, target.X, target.Y)])) error = "queueFull";
                else if (click) { pointer = target; clicked = target; }
            }
            results.Push(ModJson.Object().Set("eventSequence", eventSequence).Set("commandId", command["commandId"]).Set("status", error is null ? "queued" : "rejected").Set("code", error));
        }
        return new(results, clicked);
    }
}
