using System.Buffers.Binary;
using System.Globalization;
using System.Text;
using Netstorm.Core.Original;

// 原문 선택 본문과 그 밖의 선행/후반 범위를 구별해 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>기존 Editor 파일/설치 외곽의 원본 관측·현재값/부분 효과 계약이다.</summary>
public sealed class ExistingEditorInstallOuterTests
{
    /// <summary>원시 BYTE를 관측 문자열로만 바꾸며 NUL 뒤를 보존한다.</summary>
    private static string Hex(ReadOnlySpan<byte> bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
    /// <summary>현재 NUL 앞 물리 문자열을 읽는다.</summary>
    private static string Text(byte[] bytes)
    {
        int end = Array.IndexOf(bytes, (byte)0); if (end < 0) throw new ArgumentOutOfRangeException(nameof(bytes)); return Encoding.Latin1.GetString(bytes, 0, end);
    }
    /// <summary>문자열의 NUL까지만 쓰고 뒤 입력 패턴은 보존한다.</summary>
    private static void Name(byte[] target, string value) { byte[] bytes = Encoding.Latin1.GetBytes(value); if (bytes.Length >= target.Length) throw new ArgumentOutOfRangeException(nameof(value)); bytes.CopyTo(target, 0); target[bytes.Length] = 0; }
    /// <summary>원문 경계에서 명시 중단한 도달점이다.</summary>
    private sealed class OuterStop(string cause) : Exception(cause);

    /// <summary>앞 입력만 구성하며 제품의 필드쓰기/선택 순서는 복제하지 않는다.</summary>
    private sealed class Devices
    {
        /// <summary>원문 입력의 명시 callback 변이다.</summary>
        private readonly string _mutation;
        /// <summary>현재 Template 슬롯과 callback에서 바꿀 다른 슬롯이다.</summary>
        public uint Owner, Other;
        /// <summary>선행 prefix가 완료한 뒤의 전투 소유자/구독자/미션/Editor 입력이다.</summary>
        public uint BattleOwner = 7, Subscriber = 17, Mission, Editor = 1;
        /// <summary>파일 존재/유효성의 명시 하위 응답이다.</summary>
        private readonly uint _exists, _valid;
        /// <summary>State/Notify 호출 순번을 구별한다.</summary>
        public int StateCalls, NotifyCalls;
        /// <summary>원문의 State0 반환을 다른 물리 실패와 구별한다.</summary>
        private bool _nullState;
        /// <summary>고정9헤더/9State와 주변 바이트다.</summary>
        public readonly byte[] Headers = new byte[180], States = new byte[252];
        /// <summary>원문과 같은 고정 세 이름 버퍼이며 내용만 바뀐다.</summary>
        private readonly byte[] _current = new byte[256], _pending = new byte[256], _handle = new byte[256];
        /// <summary>실제 설정 쓰기와 외부 경계 trace다.</summary>
        public readonly SortedDictionary<string, string> Configs = new(StringComparer.Ordinal);
        /// <summary>실제 순서에만 항목을 추가한다.</summary>
        private readonly List<string> _trace = [];
        /// <summary>원본9입력 가운데 이미 완료된 prefix/옵션0 선택 본문의 입력만 준비한다.</summary>
        public Devices(string description)
        {
            string[] values = description.Split(','); Assert.Equal(9, values.Length); Assert.Equal("0", values[4]);
            int names = int.Parse(values[1], CultureInfo.InvariantCulture); Owner = uint.Parse(values[2], CultureInfo.InvariantCulture); Other = Owner == 1 ? 8u : 1u;
            Mission = uint.Parse(values[5], CultureInfo.InvariantCulture); _exists = uint.Parse(values[6], CultureInfo.InvariantCulture); _valid = uint.Parse(values[7], CultureInfo.InvariantCulture); _mutation = values[8];
            byte flags = byte.Parse(values[3], CultureInfo.InvariantCulture);
            // 사용하지 않는 헤더 BYTE까지 보존 여부를 드러내는 독립 입력이다.
            for (int offset = 0; offset < Headers.Length; offset++) Headers[offset] = unchecked((byte)(0x50 + offset));
            // 각 슬롯의 manager와 실제28BYTE State 초기값을 준비한다.
            for (int slot = 0; slot < 9; slot++)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(Headers.AsSpan(slot * 20, 4), 0x12007000u + (uint)slot * 0x20);
                // 첫 BYTE 외의 State를 서로 구별하며 제품이 나머지를 지우지 않아야 한다.
                for (int offset = 0; offset < 28; offset++) States[slot * 28 + offset] = unchecked((byte)(0x80 + slot + offset * 7)); States[slot * 28] = flags;
            }
            Array.Fill(_current, (byte)0xee); Array.Fill(_pending, (byte)0xee); Array.Fill(_handle, (byte)0xee); Name(_handle, "BeforeSubscriber");
            string[] current = ["Existing", "Existing", "Old", "", ".temp"], pending = ["Existing", "eXiStInG", "Existing", "", ".TEMP"];
            Name(_current, current[names]); Name(_pending, pending[names]);
        }
        /// <summary>입력의 명시 callback 효과만 현재 외부 저장소에 반영한다.</summary>
        private void Mutate(string boundary)
        {
            if (_mutation == boundary + "-owner") Owner = Other;
            else if (_mutation == boundary + "-name") Name(_current, "ChangedDuringInstall");
            else if (_mutation == boundary + "-editor0") Editor = 0;
            else if (_mutation == boundary + "-stop") throw new OuterStop(boundary);
        }
        /// <summary>하위 실제 호출을 먼저 기록한 뒤 명시 변이를 적용한다.</summary>
        private void Effect(string name, string text) { _trace.Add(text); Mutate(name); }
        /// <summary>원문의 다른 진입점 앞 중단을 성공으로 반환하지 않는다.</summary>
        private static void Outside(ExistingEditorInstallOutside branch) => throw new OuterStop(branch switch
        {
            ExistingEditorInstallOutside.DefaultName => "outside-new-name", ExistingEditorInstallOutside.NewFort => "outside-new-fort",
            ExistingEditorInstallOutside.InvalidFile => "outside-invalid-file", _ => "outside-mission",
        });
        /// <summary>getter callback이 owner를 바꿔도 반환한 실제 슬롯 주소는 유지한다.</summary>
        private Span<byte> State(uint selected)
        {
            StateCalls++; _trace.Add("STATE:" + selected); Mutate("state" + StateCalls);
            if (StateCalls == 2 && _mutation == "state2-returnother") selected = Other;
            if (StateCalls == 2 && _mutation == "state2-zero") { _nullState = true; return []; }
            return States.AsSpan(checked((int)selected * 28), 28);
        }
        /// <summary>각 통지 뒤의 현재 owner 변경을 구별한다.</summary>
        private void Notify(uint selected) { NotifyCalls++; Effect("notify" + NotifyCalls, "NOTIFY:" + selected); }
        /// <summary>실제 설정 인자를 기록하고 원문 callback 효과를 수행한다.</summary>
        private void Config(string key, string value)
        {
            Configs[key] = value; Effect(key == "lastEditFort" ? "lastedit" : "handleconfig", "CONFIG:" + Hex(Encoding.Latin1.GetBytes(key)) + ':' + Hex(Encoding.Latin1.GetBytes(value)));
        }
        /// <summary>기존 파일의 선택된 명시 효과만 제공하며 State|1과 재조회는 제품이 맡는다.</summary>
        public ExistingEditorFileHooks FileHooks() => new()
        {
            Path = () => { Effect("path", "PATH:456469746f7246696c65732f4578697374696e672e666f7274"); return "EditorFiles/Existing.fort"; },
            Exists = _ => { Effect("exists", "EXISTS:" + _exists); return unchecked((int)_exists); }, Owner = () => Owner,
            Load = (selected, path) => Effect("load", "LOAD:" + selected + ':' + Hex(Encoding.Latin1.GetBytes(path))),
            Valid = selected => { Effect("valid", $"VALID:{selected}:{_valid}"); return unchecked((int)_valid); },
            Manager = slot => BinaryPrimitives.ReadUInt32LittleEndian(Headers.AsSpan(checked((int)slot * 20), 4)), Assertion = line => Effect("assert", "ASSERT:" + line),
            State = State, Notify = Notify,
            Subscriber = selected => { Subscriber = 0x100 + selected; Name(_handle, "Subscriber" + selected); Effect("subscriber", $"SUBSCRIBER:{selected}:540c74:handle"); },
            Handle = () => Text(_handle), SetConfig = Config,
            Title = () => Effect("title", "TITLE:" + Hex(Encoding.Latin1.GetBytes(Text(_current))) + ':' + Hex(Encoding.Latin1.GetBytes(Text(_handle)))), Outside = Outside,
        };
        /// <summary>실제 전체 World child와 외부 UI 효과만 연결한다. 필드쓰기·현재값 선택은 본문이 맡는다.</summary>
        public ExistingEditorFortHooks FortHooks() => new()
        {
            CurrentName = () => Text(_current), PendingName = () => Text(_pending),
            Compare = (first, second) => { _trace.Add("COMPARE:" + Hex(Encoding.Latin1.GetBytes(first)) + ':' + Hex(Encoding.Latin1.GetBytes(second))); return string.Equals(first, second, StringComparison.OrdinalIgnoreCase) ? 0 : 1; },
            InMission = () => Mission, MissionName = name => { Effect("missionname", "MISSIONNAME:" + Hex(Encoding.Latin1.GetBytes(name))); return 0; },
            CloseGuide = () => { if (_mutation == "guide-clear") Mission = 0; Effect("guide", "GUIDECLOSE"); },
            SetName = name => { Name(_current, name); Effect("name", "NAME:" + Hex(Encoding.Latin1.GetBytes(name))); }, DefaultName = () => Outside(ExistingEditorInstallOutside.DefaultName),
            File = () => RawExistingEditorInstallOuter.InstallExistingEditorFile(FileHooks()),
            World = () => { Effect("player", "PLAYER:" + BattleOwner); Effect("coreread", "COREREAD:" + Owner + ":0"); Effect("recover", "RECOVER:owner=" + Owner); Effect("world", "WORLD:0"); },
            Owner = () => Owner, Deck = selected => Effect("deck", "DECK:" + selected), Priests = () => Effect("priests", "PRIESTS"), Camera = () => Effect("camera", "CAMERA"), Production = () => Effect("production", "PRODUCTION"),
            CoreWrite = selected => Effect("corewrite", "COREWRITE:" + selected), Snapshot = selected => Effect("snapshot", "SNAPSHOT:" + selected), State = State, Notify = Notify,
            StartupStateCheck = () => { Effect("startup", "STARTUP:editor=" + Editor); Effect("startup-option", "STARTUP-OPTION:0"); }, Editor = () => Editor,
            SetConfig = Config, EditorPlayers = () => Effect("editorplayers", "EDITORPLAYERS:handle=" + Hex(Encoding.Latin1.GetBytes(Text(_handle)))), Outside = Outside,
        };
        /// <summary>선택 본문의 checkpoint/중단만 관측하며 전체 State/loaded 완료로 바꾸지 않는다.</summary>
        public string Run()
        {
            try { RawExistingEditorInstallOuter.InstallExistingEditorFort(FortHooks()); return "checkpoint-editor-children-returned"; }
            catch (OuterStop stop) { return stop.Message; }
            catch (ArgumentOutOfRangeException) when (_nullState) { return "state0"; }
        }
        /// <summary>이 모듈이 소유한8필드만 관측한다. 마지막 세 값은 고정 입력 버퍼의 원문 주소 별칭이다.</summary>
        public string Values => $"{Editor},{Mission},{Owner},{BattleOwner},{Subscriber},306184192,306184704,306185216";
        /// <summary>원문 앞 다섯 물리 할당의 모든 BYTE다.</summary>
        public string Raw => string.Join(':', new[] { Headers, States, _current, _pending, _handle }.Select(bytes => Hex(bytes)));
        /// <summary>실제 설정 쓰기를 byte key 순서로 관측한다.</summary>
        public string Configuration => string.Join(';', Configs.Select(pair => Hex(Encoding.Latin1.GetBytes(pair.Key)) + '=' + Hex(Encoding.Latin1.GetBytes(pair.Value))));
        /// <summary>처음 비교부터 선택 본문의 실제 trace다.</summary>
        public string Trace => string.Join(';', _trace);
    }

    /// <summary>원문258관측 중 선행 prefix/비영 startup을 제외한 선택 본문148건을 raw/설정/trace까지 대조한다.</summary>
    [Fact]
    public void IndependentNativeProjection148Of258()
    {
        int total = 0, compared = 0, excluded = 0; HashSet<string> unique = [];
        // 제품은 앞 입력만 받으며 기대값 투영/원문 도구 오측정 제외는 실행 뒤 비교 범위에만 적용한다.
        foreach (string line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "X86", "existing-editor-install-outer-x86.tsv")))
        {
            if (line.Length == 0 || line[0] == '#') continue; string[] row = line.Split('\t'), fields = row[1].Split(','); Assert.Equal(7, row.Length); Assert.True(unique.Add(row[0] + '\t' + row[1])); total++;
            if (fields[4] != "0" || fields[8] is "poll-stop" or "cleanup-stop") { excluded++; continue; }
            var scene = new Devices(row[1]); string completion = scene.Run(); string[] values = row[3].Split(',');
            Assert.Equal(row[2], completion); Assert.Equal(string.Join(',', new[] { 3, 5, 8, 9, 10, 18, 19, 20 }.Select(at => values[at])), scene.Values);
            Assert.Equal(string.Join(':', row[4].Split(':').Take(5)), scene.Raw); Assert.Equal(row[5], scene.Configuration);
            int start = row[6].IndexOf("COMPARE:", StringComparison.Ordinal); Assert.True(start >= 0);
            string expected = string.Join(';', row[6][start..].Split(';').Where(value => !value.StartsWith("INSTALL:alternate-before=", StringComparison.Ordinal)));
            Assert.Equal(expected, scene.Trace); compared++;
        }
        Assert.Equal(258, total); Assert.Equal(148, compared); Assert.Equal(110, excluded);
    }
    /// <summary>startup 장치 누락은 앞선 저장/State/통지를 보존하고 기본 이름 장치 누락은 파일 앞에서 실패한다.</summary>
    [Fact]
    public void RequiredStartupAndDefaultNamePreserveEarlierEffects()
    {
        var scene = new Devices("1,0,1,255,0,0,1,1,none"); var hooks = scene.FortHooks(); hooks.StartupStateCheck = null;
        Assert.Throws<InvalidOperationException>(() => RawExistingEditorInstallOuter.InstallExistingEditorFort(hooks)); Assert.Equal(2, scene.StateCalls); Assert.Equal(2, scene.NotifyCalls); Assert.Equal(254, scene.States[28]);
        Assert.True(scene.Configs.ContainsKey("fort.mySubHandle")); Assert.False(scene.Configs.ContainsKey("lastEditFort"));
        var unnamed = new Devices("1,3,1,255,0,0,1,1,none"); hooks = unnamed.FortHooks(); hooks.DefaultName = null;
        Assert.Throws<InvalidOperationException>(() => RawExistingEditorInstallOuter.InstallExistingEditorFort(hooks)); Assert.Equal(0, unnamed.StateCalls); Assert.Empty(unnamed.Configs);
    }
    /// <summary>기본 이름 부모가 복귀하면 같은 파일 부모를 계속하고 미션 요청은 상태가 바뀌어도 false로 조기 반환한다.</summary>
    [Fact]
    public void DefaultNameAndRequestedMissionReturnWithoutEditorWorld()
    {
        string current = ".temporary"; int names = 0, files = 0, requests = 0; uint mission = 0;
        var hooks = new ExistingEditorFortHooks { CurrentName = () => current, PendingName = () => current, Compare = (_, _) => 0, InMission = () => mission,
            DefaultName = () => { names++; current = "New Fort"; }, File = () => { Assert.Equal("New Fort", current); files++; mission = 1; }, RequestMission = () => { requests++; mission = 0; } };
        Assert.False(RawExistingEditorInstallOuter.InstallExistingEditorFort(hooks)); Assert.Equal((1, 1, 1), (names, files, requests));
    }
    /// <summary>파일 부재의 분기 소비자가 복귀해도 부모가 정상 성공으로 계속하지 않는다.</summary>
    [Fact]
    public void ReturnedOutsideConsumerIsRejected()
    {
        ExistingEditorInstallOutside? branch = null; var hooks = new ExistingEditorFileHooks { Path = () => "missing", Exists = _ => 0, Outside = selected => branch = selected };
        Assert.Throws<InvalidOperationException>(() => RawExistingEditorInstallOuter.InstallExistingEditorFile(hooks)); Assert.Equal(ExistingEditorInstallOutside.NewFort, branch);
    }
}
