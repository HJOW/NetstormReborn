// 월드 사제 메뉴의 순수 판정을 검사한다.
using System.Runtime.InteropServices;
using Netstorm.Client.Gump;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 RawWorldPriestMenuTests, Scene 형식이 있다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj 사제 메뉴 본체의 DN 순수 판정을 확인한다.</summary>
/// <remarks>2026-12-14 R6-G5c2b2에서 추가했다. 근거: cpppj src/client/RawPriestMenu.cpp 75~137행이다. 제품 호출자 결선과 실제 창 확인은 단위 문서에 둔다.</remarks>
public sealed class RawWorldPriestMenuTests
{
    /// <summary>검사 풀·TYPE·프레임·Player·제외목을 만든다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, true);
        /// <summary>같은 현재 TYPE 표다.</summary>
        public readonly OriginalTypeRecord[] Types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        /// <summary>같은 물리프레임 표다.</summary>
        public readonly RiftTypeFrames[] Frames = new RiftTypeFrames[188];
        /// <summary>같은 9×180 Player 기록이다.</summary>
        public readonly byte[] Players = new byte[9 * 180];
        /// <summary>실제 제외목이다.</summary>
        public readonly RawPostPopList Excluded = new();
        /// <summary>같은 내용물 전역이다.</summary>
        public readonly ContainedFinderState Contained = new();
        /// <summary>호출 기록이다.</summary>
        public readonly List<string> Calls = [];
        /// <summary>현재 기술 SID다.</summary>
        public uint TechnologySid;
        /// <summary>현재 SP·비용이다.</summary>
        public float Money = 1000f;
        /// <summary>현재 비용이다.</summary>
        public int Cost;
        /// <summary>현재 허용 여부다.</summary>
        public bool AllowedValue = true;

        /// <summary>슬롯을 쓴다.</summary>
        public void Put(int sid, int offset, uint value, int width = 4)
        {
            Span<byte> raw = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(Pool.Slot(sid)), Pool.SlotStride);
            // 슬롯의 지정 오프셋에 값을 리틀 엔디언으로 width바이트 쓴다.
            for (int i = 0; i < width; i++) raw[offset + i] = (byte)(value >> (8 * i));
        }

        /// <summary>행 작성만 따로 관측할 때 쓰는 대체 장치다. null이면 호출 기록에 남긴다.</summary>
        public Action<string, uint, uint, bool>? ItemOverride;

        /// <summary>기본 갈고리를 만든다.</summary>
        public WorldPriestMenuHooks Hooks() => new()
        {
            HasEvent = (_, _) => false,
            Immobile = _ => false,
            CurrentTechnology = () => TechnologySid,
            ContainedType = (_, _, _) => 0u,
            Allowed = _ => AllowedValue,
            Cost = _ => Cost,
            Money = _ => Money,
            Description = type => "Type" + type,
            Format = (key, values) => { Calls.Add($"format:{key}"); return PlayerMenuText.Format(key, values); },
            BeginFancy = () => Calls.Add("beginFancy"),
            BeginVertical = () => Calls.Add("beginVertical"),
            Title = text => Calls.Add($"title:{text}"),
            TakeMenu = () => { Calls.Add("takeMenu"); return 77u; },
            Submenu = (label, _, _) => Calls.Add($"submenu:{label}"),
            Item = (label, command, parameter, enabled) =>
            {
                if (ItemOverride is not null) ItemOverride(label, command, parameter, enabled);
                else Calls.Add($"item:{label},{command:X8}");
            },
            BaseMenu = sid => Calls.Add($"base:{sid}"),
            Tell = key => Calls.Add($"tell:{key}"),
            CreatePreview = (_, _) => 9,
            TakePreview = (form, flags) => Calls.Add($"take:{form},{flags:X}"),
            Separator = () => Calls.Add("separator"),
        };

        /// <summary>프레임 표를 채운다.</summary>
        public void FillFrames()
        {
            // 모든 타입에 프레임 코드 하나짜리 프레임 표를 채운다.
            for (int i = 0; i < Frames.Length; i++) Frames[i] = new RiftTypeFrames([new RiftFrameCode((byte)'A', 0, 0, 0)]);
        }
    }

    /// <summary>소유가 다르면 기본 메뉴만 호출한다.</summary>
    [Fact]
    public void ForeignPriestFallsBackToBase()
    {
        var scene = new Scene(); scene.FillFrames();
        scene.Put(5, 10, 70, 1); scene.Put(5, 34, 2, 1);
        var state = new WorldPriestMenuState();
        new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, scene.Hooks()).Open(5);
        Assert.Equal(["base:5"], scene.Calls);
    }

    /// <summary>소유 사제는 건설 메뉴를 작성하고 기본 메뉴로 끝낸다.</summary>
    [Fact]
    public void OwnedPriestBuildsMenu()
    {
        var scene = new Scene(); scene.FillFrames();
        scene.Put(5, 10, 70, 1); scene.Put(5, 34, 1, 1); scene.Put(5, 36, 0, 4);
        var state = new WorldPriestMenuState();
        new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, scene.Hooks()).Open(5);
        Assert.Contains("title:Construct Building\n", scene.Calls);
        Assert.Contains(scene.Calls, c => c.StartsWith("submenu:") && c.Contains("Temple"));
        Assert.Contains("base:5", scene.Calls);
    }

    /// <summary>워크샾 행은 표시 순서의 계열(3·0·1·2)이 현재 기술에 있을 때만 켜진다.</summary>
    /// <remarks>2026-12-19 2.299에서 계열 번호에 3을 두 번 더해 Rain 신전의 Rain Workshop이 꺼지던 결함을 고정하려고 추가했다.</remarks>
    [Theory]
    [InlineData(3, 0)]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    public void WorkshopRowsEnableByDisplayOrderTheme(int theme, int enabledRow)
    {
        var scene = new Scene(); scene.FillFrames();
        scene.Put(5, 10, 70, 1); scene.Put(5, 34, 1, 1); scene.Put(5, 36, 0, 4);
        // 현재 기술 부모(100)의 내용물 하나(101)가 해당 계열의 기술이다.
        scene.TechnologySid = 100; scene.Put(100, 6, 101, 2); scene.Put(101, 10, 6, 1); scene.Put(101, 18, 50, 2); scene.Put(101, 20, 4, 2);
        scene.Types[50].Theme = theme;
        var rows = new List<(uint Type, bool Enabled)>();
        scene.ItemOverride = (_, _, parameter, enabled) =>
        {
            uint type = parameter >> 16;
            if (type is >= 85 and <= 88) rows.Add((type, enabled));
        };
        var state = new WorldPriestMenuState { WorkshopMode = true };
        new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, scene.Hooks()).Open(5);
        Assert.Equal(Enumerable.Range(0, 4).Select(index => (85u + (uint)index, index == enabledRow)), rows);
    }

    /// <summary>금액 부족은 안내 뒤 거짓이다.</summary>
    [Fact]
    public void SelectBuildWithoutBucksFails()
    {
        var scene = new Scene(); scene.FillFrames(); scene.Cost = 100; scene.Money = 0f;
        scene.Put(5, 10, 70, 1);
        var state = new WorldPriestMenuState();
        Assert.False(new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, scene.Hooks()).SelectBuild(70, 5));
        Assert.Contains("tell:BuildNoBucks", scene.Calls);
    }

    /// <summary>성공하면 미리보기를 커서로 넘기고 참이다.</summary>
    [Fact]
    public void SelectBuildTakesPreview()
    {
        var scene = new Scene(); scene.FillFrames(); scene.Cost = 0;
        var state = new WorldPriestMenuState();
        Assert.True(new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, scene.Hooks()).SelectBuild(70, 5));
        Assert.Contains("take:9,160", scene.Calls);
    }

    /// <summary>건설 명령 인자는 상위 TYPE·하위 사제 SID다. 8060929는 사제 1이며 사제 5의 올바른 값은 8060933이다.</summary>
    /// <remarks>2.164 실제 창에서 8060929(사제 1, 빈 슬롯 VT:0)로 `내용물 부모의 미복원 VT: 0`이 났다. 2026-12-14 R6-G5c2b4에서 추가했다.</remarks>
    [Fact]
    public void PriestBuildCommandEncodesTypeAndPriest()
    {
        uint correct = unchecked((123u << 16) | 5u);
        Assert.Equal(8060933u, correct);
        Assert.Equal(123u, correct >> 16);
        Assert.Equal(5u, correct & 0xffffu);
        uint wrong = 8060929u;
        Assert.Equal(123u, wrong >> 16);
        Assert.Equal(1u, wrong & 0xffffu);
    }

    /// <summary>사제 SID를 미리보기 생성 부모로 그대로 전달한다.</summary>
    /// <remarks>부모가 바뀌면 빈 슬롯(VT:0)에 부착해 내용물 통지가 실패한다. 2026-12-14 R6-G5c2b4에서 추가했다.</remarks>
    [Fact]
    public void SelectBuildPassesPriestSidToCreatePreview()
    {
        var scene = new Scene(); scene.FillFrames(); scene.Cost = 0;
        var state = new WorldPriestMenuState();
        int seenParent = 0; uint seenType = 0;
        WorldPriestMenuHooks hooks = new()
        {
            HasEvent = (_, _) => false,
            Immobile = _ => false,
            CurrentTechnology = () => scene.TechnologySid,
            ContainedType = (_, _, _) => 0u,
            Allowed = _ => true,
            Cost = _ => scene.Cost,
            Money = _ => scene.Money,
            Description = type => "Type" + type,
            Format = (key, values) => PlayerMenuText.Format(key, values),
            BeginFancy = () => { },
            BeginVertical = () => { },
            Title = _ => { },
            TakeMenu = () => 77u,
            Submenu = (_, _, _) => { },
            Item = (_, _, _, _) => { },
            BaseMenu = _ => { },
            Tell = _ => { },
            CreatePreview = (parent, type) => { seenParent = parent; seenType = type; return 9; },
            TakePreview = (form, flags) => scene.Calls.Add($"take:{form},{flags:X}"),
            Separator = () => { },
        };
        Assert.True(new RawWorldPriestMenu(scene.Pool, scene.Types, scene.Frames, scene.Players, scene.Excluded, scene.Contained, state, hooks).SelectBuild(123, 5));
        Assert.Equal(5, seenParent);
        Assert.Equal(123u, seenType);
        Assert.Contains("take:9,160", scene.Calls);
    }

    /// <summary>내용물 없는 운반체는 Damageable만 작성한다.</summary>
    [Fact]
    public void EmptyCarrierWritesDamageableOnly()
    {
        var scene = new Scene(); scene.FillFrames();
        scene.Put(8, 10, 70, 1); scene.Put(8, 34, 1, 1);
        var state = new WorldCarrierMenuState();
        var hooks = new WorldCarrierMenuHooks
        {
            GroundImmobile = _ => false,
            MovementType = _ => 0u,
            FindPath = (_, _) => 0,
            PathActive = _ => false,
            DropPoint = (_, _) => new float[] { 10f, 20f },
            Description = type => "Type" + type,
            Format = (key, values) => PlayerMenuText.Format(key, values),
            Header = value => scene.Calls.Add($"header:{value}"),
            Item = (label, command, _, _) => scene.Calls.Add($"item:{label},{command:X8}"),
            DamageableMenu = target => scene.Calls.Add($"damageable:{target}"),
            HasEvent = (_, _) => false,
            PatchCost = _ => 0,
            Money = _ => 1000f,
        };
        new RawWorldCarrierMenu(scene.Pool, scene.Types, scene.Contained, state, hooks).Open(8);
        Assert.Equal(["damageable:8"], scene.Calls);
    }
}
