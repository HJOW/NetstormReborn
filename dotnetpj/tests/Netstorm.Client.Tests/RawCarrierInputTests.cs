using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 원본 Carrier.cpp의 커서 평가·강조·클릭 명령·이동 확인 음향을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>cpppj/src/client/RawCarrierInput.cpp의 평가·강조·분배·확인을 검사한다.</summary>
public sealed class RawCarrierInputTests
{
    /// <summary>같은 풀·TYPE·음향·장부와 호출 기록이다.</summary>
    private sealed class Scene
    {
        /// <summary>같은 실제 10.78 풀이다.</summary>
        public readonly RawSidPool Pool = new(24000, false);

        /// <summary>현재 188TYPE다.</summary>
        public readonly List<OriginalTypeRecord> Types = [];

        /// <summary>현재 TYPE 음향 핸들이다.</summary>
        public readonly List<CarrierInputType> Audio = [];

        /// <summary>실제 SoundProcess와 공유하는 장부다.</summary>
        public readonly uint[] Stamps = new uint[188];

        /// <summary>같은 원본 프레임이다.</summary>
        public uint Frame = 100;

        /// <summary>커서·희생·진단 표시의 현재 전역이다.</summary>
        public readonly CarrierInputState State = new();

        /// <summary>실제 호출 기록이다.</summary>
        public readonly List<string> Calls = [];

        /// <summary>포획 후보·너겟이다.</summary>
        public (Sid Candidate, bool Nugget) CandidateValue;

        /// <summary>내용물 SID다.</summary>
        public Sid ContainedValue;

        /// <summary>배치 검사 반환점이다.</summary>
        public (float X, float Y) DropValue;

        /// <summary>같은 Graph 번호다.</summary>
        public uint GraphValue = 9;

        /// <summary>지면 연결 결과다.</summary>
        public bool ConnectedValue = true;

        /// <summary>spot BYTE다.</summary>
        public uint SurfaceValue;

        /// <summary>간헐천·귀환·제단이다.</summary>
        public Sid GeyserValue, PlaceValue, DaisValue;

        /// <summary>간헐천·제단 조건이다.</summary>
        public bool GeyserOk = true, AltarOk = true;

        /// <summary>로컬 소유자·다중 선택이다.</summary>
        public uint LocalValue = 1, MultipleValue;

        /// <summary>희생 조건이다.</summary>
        public bool CheckingValue, EarlyValue;

        /// <summary>난수 결과다.</summary>
        public int RandomValue = 1500;

        /// <summary>이동 불가 여부다.</summary>
        public bool ImmobileValue;

        /// <summary>부모 SID다.</summary>
        public int Parent = 5;

        /// <summary>부모 TYPE 번호다.</summary>
        public int ParentType = 3;

        /// <summary>부모 소유자다.</summary>
        public byte ParentOwner = 1;

        /// <summary>부모 40번 BYTE다.</summary>
        public byte ParentFlags;

        /// <summary>부모 위치다.</summary>
        public (float X, float Y) ParentPoint = (100, 100);

        /// <summary>후보 위치다.</summary>
        public (float X, float Y) CandidatePoint = (100, 100);

        /// <summary>타입 표와 객체 슬롯을 갖춘 운반물 입력 시험 장면을 만든다.</summary>
        public Scene()
        {
            // 타입 188개의 타입 레코드와 음향 정보를 채운다.
            for (int index = 0; index < 188; index++)
            {
                Types.Add(new OriginalTypeRecord());
                Audio.Add(new CarrierInputType());
            }

            // SID 5~30을 차례로 할당한다.
            for (int sid = 5; sid <= 30; sid++)
            {
                Assert.Equal(sid, Pool.Allocate(SidAllocation.Client));
            }

            Put(Parent, ParentType, ParentOwner, ParentFlags, ParentPoint);
        }

        /// <summary>같은 풀 슬롯의 TYPE·소유자·상태·위치를 기록한다.</summary>
        public void Put(int sid, int type, byte owner, byte flags = 0, (float X, float Y)? point = null)
        {
            Span<byte> raw = Pool.AllocatedBytes(sid);
            raw[10] = unchecked((byte)type); raw[34] = owner; raw[40] = flags;
            (float X, float Y) at = point ?? (0, 0);
            BitConverter.GetBytes(at.X).CopyTo(raw[14..]);
            BitConverter.GetBytes(at.Y).CopyTo(raw[18..]);
        }

        /// <summary>TYPE의 genus·flags를 기록한다.</summary>
        public void Type(int type, uint flags1, uint flags2)
        {
            Types[type].Flags1 = flags1; Types[type].Flags2 = flags2;
        }

        /// <summary>실제 입력 몸체를 만든다.</summary>
        public RawCarrierInput Body() => new(Pool, Types, Audio, Stamps, () => Frame, State, Hooks());

        /// <summary>실제 갈고리 묶음을 만든다.</summary>
        public CarrierInputHooks Hooks() => new()
        {
            Immobile = _ => ImmobileValue,
            Content = (_, _) => ContainedValue,
            Candidate = (_, _) => CandidateValue,
            DropPoint = (_, _) => DropValue,
            Graph = _ => GraphValue,
            Connected = (_, _) => ConnectedValue,
            Surface = _ => SurfaceValue,
            Geyser = _ => GeyserValue,
            ReturnPlace = _ => PlaceValue,
            DaisAt = _ => DaisValue,
            ValidGeyser = (_, _) => GeyserOk,
            AltarAllowed = (_, _) => AltarOk,
            LocalOwner = () => LocalValue,
            Multiple = () => MultipleValue,
            Checking = () => CheckingValue,
            EarlySacrifice = () => EarlyValue,
            Assertion = line => Calls.Add($"assert:{line}"),
            Highlight = mode => Calls.Add($"highlight:{mode}"),
            SelectCursor = code => Calls.Add($"cursor:{code}"),
            Select = (a, b, c) => Calls.Add($"select:{a},{b},{c}"),
            Request = (sid, at, kind) => Calls.Add($"request:{sid.Value},{at.X},{at.Y},{kind}"),
            Pickup = sid => Calls.Add($"pickup:{sid.Value}"),
            DropCargo = (sid, kind) => Calls.Add($"drop:{sid.Value},{kind}"),
            EarlyLocal = () => Calls.Add("earlyLocal"),
            RefreshCursor = () => Calls.Add("refresh"),
            EarlyRemote = owner => Calls.Add($"earlyRemote:{owner}"),
            ShowSacrifice = target => Calls.Add($"show:{target}"),
            Marker = (at, kind) => Calls.Add($"marker:{at.X},{at.Y},{kind}"),
            Random = (_, _) => RandomValue,
            NamedSound = (priest, index) => Calls.Add($"named:{priest},{index}"),
            Sound = handle => Calls.Add($"sound:{handle}"),
        };
    }

    /// <summary>같은 PATCH/TYPE/음향 장부 폭을 검증한다.</summary>
    [Fact]
    public void BadStorageThrows()
    {
        var scene = new Scene();
        Assert.Throws<ArgumentException>(() => new RawCarrierInput(scene.Pool, scene.Types.GetRange(0, 10), scene.Audio, scene.Stamps, () => 1, scene.State, scene.Hooks()));
        Assert.Throws<ArgumentException>(() => new RawCarrierInput(scene.Pool, scene.Types, scene.Audio.GetRange(0, 10), scene.Stamps, () => 1, scene.State, scene.Hooks()));
        Assert.Throws<ArgumentException>(() => new RawCarrierInput(scene.Pool, scene.Types, scene.Audio, new uint[10], () => 1, scene.State, scene.Hooks()));
    }

    /// <summary>물리 밖 SID는 거부한다.</summary>
    [Fact]
    public void OutOfRangeSidThrows()
    {
        var scene = new Scene();
        var point = new RawPathPoint(0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Body().Evaluate(new Sid(0), ref point));
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Body().Evaluate(new Sid(60000), ref point));
    }

    /// <summary>물리 밖 TYPE은 거부한다.</summary>
    [Fact]
    public void OutOfRangeTypeThrows()
    {
        var scene = new Scene();
        scene.Put(5, 200, 1);
        scene.Type(3, 0, 0x30000);
        var point = new RawPathPoint(0, 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>운반체가 아니면 진단 뒤 6을 기록한다.</summary>
    [Fact]
    public void NonCarrierAssertsAndStops()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        var point = new RawPathPoint(0, 0);
        Assert.Equal(6u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal(["assert:1974"], scene.Calls);
        Assert.Equal(6u, scene.State.Cursor);
    }

    /// <summary>상태 비트가 서 있으면 6을 기록한다.</summary>
    [Fact]
    public void StateBitStops()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.Put(5, 3, 1, 0x20);
        var point = new RawPathPoint(0, 0);
        Assert.Equal(6u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal(6u, scene.State.Cursor);
        Assert.Empty(scene.Calls);
    }

    /// <summary>이동 불가면 6을 기록한다.</summary>
    [Fact]
    public void ImmobileStops()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.ImmobileValue = true;
        var point = new RawPathPoint(0, 0);
        Assert.Equal(6u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal(6u, scene.State.Cursor);
    }

    /// <summary>자기 사각형의 내용물은 배치 검사를 호출하고 6을 돌린다.</summary>
    [Fact]
    public void InsideContainedCallsDropPoint()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.Put(9, 4, 2);
        scene.ContainedValue = new Sid(9);
        scene.Type(4, 0, 0);
        scene.DropValue = (7, 8);
        var point = new RawPathPoint(100, 100);
        Assert.Equal(6u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal((-10000, -10000), scene.State.InsidePoint);
    }

    /// <summary>자기 사각형의 같은 Graph 후보는 8을 돌린다.</summary>
    [Fact]
    public void InsideSameGraphReturnsPickup()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.CandidateValue = (new Sid(9), false);
        var point = new RawPathPoint(100, 100);
        Assert.Equal(8u, scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>자기 사각형의 후보가 없으면 6을 돌린다.</summary>
    [Fact]
    public void InsideWithoutCandidateStops()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        var point = new RawPathPoint(100, 100);
        Assert.Equal(6u, scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>바깥 제단은 점을 옮기고 0x11을 기록한다.</summary>
    [Fact]
    public void OutsideDaisMovesPoint()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000 | 0x200000);
        scene.Put(11, 4, 2, 0, (200, 210));
        scene.DaisValue = new Sid(11);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(0x11u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal((200, 210), (point.X, point.Y));
        Assert.Equal(0x11u, scene.State.Cursor);
    }

    /// <summary>바깥 간헐천은 점을 옮기고 3을 기록한다.</summary>
    [Fact]
    public void OutsideGeyserMovesPoint()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000);
        scene.ConnectedValue = false;
        scene.SurfaceValue = 2;
        scene.Put(12, 4, 2, 0, (300, 310));
        scene.GeyserValue = new Sid(12);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(3u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal((300, 310), (point.X, point.Y));
    }

    /// <summary>연결됐으나 제단이 없으면 0x12를 기록한다.</summary>
    [Fact]
    public void ConnectedWithoutDaisMarksTwelve()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(0x12u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal(0x12u, scene.State.Cursor);
    }

    /// <summary>연결된 제단은 3점 오프셋으로 3을 기록한다.</summary>
    [Fact]
    public void ConnectedDaisOffsetsPoint()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000);
        scene.Put(13, 4, 2, 0, (200, 210));
        scene.DaisValue = new Sid(13);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(3u, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal((197, 207), (point.X, point.Y));
    }

    /// <summary>바깥 같은 Graph 후보는 0xd를 기록한다.</summary>
    [Fact]
    public void OutsideSameGraphMarksMove()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000);
        scene.CandidateValue = (new Sid(9), true);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(0xdu, scene.Body().Evaluate(new Sid(5), ref point));
        Assert.Equal(0xdu, scene.State.Cursor);
    }

    /// <summary>사제 genus의 후보는 0xd를 직접 돌린다.</summary>
    [Fact]
    public void PriestGenusReturnsMove()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000 | 0x20000);
        scene.CandidateValue = (new Sid(9), false);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(0xdu, scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>사제 genus의 간헐천은 3을 직접 돌린다.</summary>
    [Fact]
    public void PriestGenusGeyserReturnsThree()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000 | 0x20000);
        scene.SurfaceValue = 2;
        scene.GeyserValue = new Sid(9);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(3u, scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>사제 genus의 끝점은 0x12를 직접 돌린다.</summary>
    [Fact]
    public void PriestGenusEmptyReturnsTwelve()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000 | 0x20000);
        var point = new RawPathPoint(50, 50);
        Assert.Equal(0x12u, scene.Body().Evaluate(new Sid(5), ref point));
    }

    /// <summary>0번 강조는 진단만 한다.</summary>
    [Fact]
    public void ZeroHighlightAsserts()
    {
        var scene = new Scene();
        scene.Body().Highlight(0, new RawPathPoint(0, 0), 0);
        Assert.Equal(["assert:206"], scene.Calls);
    }

    /// <summary>진단 표시는 타입을 순환하고 커서를 갱신한다.</summary>
    [Fact]
    public void MarkersCycleTypes()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.State.Markers = true;
        scene.State.MarkerTypes = [11u, 22u];
        scene.Body().Highlight(5, new RawPathPoint(100, 100), 1);
        Assert.Equal(["marker:100,100,11", "refresh", "cursor:18"], scene.Calls);
        Assert.Equal(1, scene.State.MarkerCounter);
    }

    /// <summary>표시 타입이 비면 거부한다.</summary>
    [Fact]
    public void MarkersWithoutTypesThrow()
    {
        var scene = new Scene();
        scene.State.Markers = true;
        Assert.Throws<InvalidOperationException>(() => scene.Body().Highlight(5, new RawPathPoint(0, 0), 0));
    }

    /// <summary>다중 선택이면 평가 없이 0x12를 지정한다.</summary>
    [Fact]
    public void MultipleSkipsEvaluate()
    {
        var scene = new Scene();
        scene.MultipleValue = 1;
        scene.Body().Highlight(5, new RawPathPoint(0, 0), 0);
        Assert.Equal(["cursor:18"], scene.Calls);
    }

    /// <summary>같은 프레임이면 음향을 생략한다.</summary>
    [Fact]
    public void SameFrameSkipsSound()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        scene.Stamps[3] = 100;
        scene.Body().Acknowledge(new Sid(5), 0);
        Assert.Empty(scene.Calls);
    }

    /// <summary>사제는 경계 안 인덱스를 그대로 쓴다.</summary>
    [Fact]
    public void PriestUsesGivenIndex()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        scene.State.PriestType = 3;
        scene.Body().Acknowledge(new Sid(5), 1);
        Assert.Equal(["named:True,1"], scene.Calls);
        Assert.Equal(100u, scene.Stamps[3]);
    }

    /// <summary>사제 경계 밖은 난수로 고른다.</summary>
    [Fact]
    public void PriestOutOfRangeUsesRandom()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        scene.State.PriestType = 3;
        scene.RandomValue = 1500;
        scene.Body().Acknowledge(new Sid(5), 9);
        Assert.Equal(["named:True,1"], scene.Calls);
    }

    /// <summary>골렘은 경계 안 인덱스를 그대로 쓴다.</summary>
    [Fact]
    public void GolemUsesGivenIndex()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        scene.State.GolemType = 3;
        scene.Body().Acknowledge(new Sid(5), 4);
        Assert.Equal(["named:False,4"], scene.Calls);
    }

    /// <summary>일반 TYPE은 이동 음향을 쓴다.</summary>
    [Fact]
    public void NormalUsesMoveSound()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0);
        scene.Audio[3] = new CarrierInputType { MoveSound = 77 };
        scene.Body().Acknowledge(new Sid(5), 0);
        Assert.Equal(["sound:77"], scene.Calls);
    }

    /// <summary>0번 분배는 강조만 한다.</summary>
    [Fact]
    public void ZeroCommitHighlights()
    {
        var scene = new Scene();
        scene.Body().Commit(0, new RawPathPoint(0, 0));
        Assert.Equal(["highlight:0"], scene.Calls);
    }

    /// <summary>바쁨 비트가 서 있으면 돌아간다.</summary>
    [Fact]
    public void BusyCommitReturns()
    {
        var scene = new Scene();
        scene.Put(5, 3, 1, 1, (100, 100));
        scene.Type(3, 0, 0x30000);
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Empty(scene.Calls);
    }

    /// <summary>사제 이동 분배는 확인 뒤 요청한다.</summary>
    [Fact]
    public void MoveCommitRequests()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000 | 0x20000);
        scene.CandidateValue = (new Sid(9), false);
        scene.Audio[3] = new CarrierInputType { MoveSound = 55 };
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(["sound:55", "request:5,50,50,0"], scene.Calls);
    }

    /// <summary>포획 분배는 포획 뒤 선택 해제한다.</summary>
    [Fact]
    public void PickupCommitSelects()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000);
        scene.CandidateValue = (new Sid(9), false);
        scene.Body().Commit(5, new RawPathPoint(100, 100));
        Assert.Equal(["pickup:5", "select:0,0,1"], scene.Calls);
    }

    /// <summary>사제 이동 분배는 7·5 아래를 고정하고 요청한다.</summary>
    [Fact]
    public void ClampCommitRequests()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x30000 | 0x20000);
        scene.CandidateValue = (new Sid(9), false);
        scene.Audio[3] = new CarrierInputType { MoveSound = 55 };
        scene.Body().Commit(5, new RawPathPoint(1, 1));
        Assert.Equal(["sound:55", "request:5,7,5,0"], scene.Calls);
    }

    /// <summary>없는 제단 분배는 진단한다.</summary>
    [Fact]
    public void SacrificeWithoutDaisAsserts()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000 | 0x200000);
        scene.Put(11, 4, 2, 0, (200, 210));
        var queue = new Queue<Sid>([new Sid(11), default]);
        var custom = new CarrierInputHooks
        {
            Immobile = _ => false,
            Content = (_, _) => default,
            Candidate = (_, _) => (default, false),
            DropPoint = (_, _) => (0, 0),
            Graph = _ => 9,
            Connected = (_, _) => true,
            Surface = _ => 0,
            Geyser = _ => default,
            ReturnPlace = _ => default,
            DaisAt = _ => queue.Dequeue(),
            ValidGeyser = (_, _) => true,
            AltarAllowed = (_, _) => true,
            LocalOwner = () => 1,
            Multiple = () => 0,
            Checking = () => false,
            EarlySacrifice = () => false,
            Assertion = line => scene.Calls.Add($"assert:{line}"),
            Highlight = mode => scene.Calls.Add($"highlight:{mode}"),
            SelectCursor = code => scene.Calls.Add($"cursor:{code}"),
            Select = (a, b, c) => scene.Calls.Add($"select:{a},{b},{c}"),
            Request = (sid, at, kind) => scene.Calls.Add($"request:{sid.Value},{at.X},{at.Y},{kind}"),
            Pickup = sid => scene.Calls.Add($"pickup:{sid.Value}"),
            DropCargo = (sid, kind) => scene.Calls.Add($"drop:{sid.Value},{kind}"),
            EarlyLocal = () => scene.Calls.Add("earlyLocal"),
            RefreshCursor = () => scene.Calls.Add("refresh"),
            EarlyRemote = owner => scene.Calls.Add($"earlyRemote:{owner}"),
            ShowSacrifice = target => scene.Calls.Add($"show:{target}"),
            Marker = (at, kind) => scene.Calls.Add($"marker:{at.X},{at.Y},{kind}"),
            Random = (_, _) => 1500,
            NamedSound = (priest, index) => scene.Calls.Add($"named:{priest},{index}"),
            Sound = handle => scene.Calls.Add($"sound:{handle}"),
        };
        var body = new RawCarrierInput(scene.Pool, scene.Types, scene.Audio, scene.Stamps, () => scene.Frame, scene.State, custom);
        body.Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(["assert:339"], scene.Calls);
    }

    /// <summary>검사 중이면 진단을 남긴다.</summary>
    [Fact]
    public void SacrificeCheckingAsserts()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000 | 0x200000);
        scene.Put(11, 4, 2, 0, (200, 210));
        scene.DaisValue = new Sid(11);
        scene.Audio[3] = new CarrierInputType { MoveSound = 55 };
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(0x11u, scene.State.Cursor);
        scene.Type(3, 0, 0x10000);
        scene.ContainedValue = new Sid(9);
        scene.CandidateValue = (new Sid(9), false);
        scene.CheckingValue = true;
        scene.Calls.Clear();
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal("assert:346", scene.Calls[0]);
    }

    /// <summary>조기 희생은 로컬·원격을 가른다.</summary>
    [Fact]
    public void EarlySacrificeBranches()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000 | 0x200000);
        scene.Put(11, 4, 2, 0, (200, 210));
        scene.DaisValue = new Sid(11);
        scene.EarlyValue = true;
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(["earlyLocal"], scene.Calls);
        var remote = new Scene();
        remote.Type(3, 0, 0x10000 | 0x200000);
        remote.Put(11, 4, 2, 0, (200, 210));
        remote.DaisValue = new Sid(11);
        remote.EarlyValue = true;
        remote.LocalValue = 9;
        remote.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(["earlyRemote:1"], remote.Calls);
    }

    /// <summary>정상 희생은 요청·장부·표시 순서다.</summary>
    [Fact]
    public void SacrificeRequestsAndShows()
    {
        var scene = new Scene();
        scene.Type(3, 0, 0x10000 | 0x200000);
        scene.Put(11, 4, 2, 0, (200, 210));
        scene.DaisValue = new Sid(11);
        scene.Audio[3] = new CarrierInputType { MoveSound = 55 };
        scene.Body().Commit(5, new RawPathPoint(50, 50));
        Assert.Equal(["request:5,200,210,1", "sound:55", "show:11"], scene.Calls);
        Assert.Equal(11u, scene.State.Dais);
    }
}
