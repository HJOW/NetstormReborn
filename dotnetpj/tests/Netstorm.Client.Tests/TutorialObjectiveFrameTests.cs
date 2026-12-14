using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 제품 프레임 호출자의 단계·예약·타이머 문구 전환을 검사한다.

/// <summary>cpp UpdateTutorialObjective의 CurrentKey→번역→Wrap→Sync 결선을 실제 gate·번역·글꼴로 확인한다.</summary>
public sealed class TutorialObjectiveFrameTests
{
    /// <summary>검사 전용 가짜 공통 등록표·출력 경계다.</summary>
    private sealed class FakeHosts
    {
        /// <summary>토큰별 생성 serial과 생존 여부다.</summary>
        public readonly Dictionary<uint, (uint Serial, bool Alive)> Nodes = [];
        /// <summary>다음 생성에 쓸 토큰 번호다.</summary>
        public uint NextToken = 1;
        /// <summary>다음 생성에 쓸 serial 번호다.</summary>
        public uint NextSerial = 500;
        /// <summary>생성된 토큰 순서다.</summary>
        public readonly List<uint> Created = [];
        /// <summary>표시 전용으로 켠 쌍이다.</summary>
        public readonly HashSet<(uint Token, uint Serial)> DisplayOnly = [];
        /// <summary>같은 문구 재동기화·문구 변경 뒤 노드와 표식이 남지 않음을 확인하는 호스트 묶음이다.</summary>
        public TutorialObjectiveGumpHosts Hosts() => new()
        {
            Create = color => { uint token = NextToken++; Nodes[token] = (NextSerial++, true); Created.Add(token); return token; },
            TryGetNode = token => Nodes.TryGetValue(token, out var node) ? node : null,
            SetDisplayOnly = (token, serial, enabled) =>
            {
                if (enabled)
                {
                    if (!Nodes.TryGetValue(token, out var node) || node.Serial != serial) throw new InvalidOperationException("표시 전용 serial 불일치");
                    DisplayOnly.Add((token, serial));
                }
                else DisplayOnly.Remove((token, serial));
            },
            Kill = token => { Nodes.Remove(token); },
            AppendText = (token, bytes, context, length) => { },
            Fit = (token, padWidth, padHeight) => { },
            Attach = (token, x, y, root, mode) => { },
        };
    }

    /// <summary>실제 .chfnt 글꼴을 읽는다.</summary>
    private static Netstorm.Client.Display.BitmapFont LoadSlotZero()
    {
        string? directory = GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        return new Netstorm.Client.Display.BitmapFont(File.ReadAllBytes(Path.Combine(directory!, "d", "!Arial.normal.14.700.chfnt")));
    }

    /// <summary>두 영어 키의 최소 번역표다.</summary>
    private static Func<string, string> Table() =>
        text => text switch
        {
            "Place a total of 8 bridges." => "Place a total of 8 bridges.",
            "Place a total of 19 bridges." => "Place a total of 19 bridges.",
            _ => text,
        };

    /// <summary>단계가 바뀌면 표시 바이트도 바뀐다.</summary>
    [Fact]
    public void StageAdvanceChangesDisplayedBytes()
    {
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 1, Stage = 'B', LockFrames = 0 };
        byte[]? first = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(first);
        Assert.Equal("Place a total of 8 bridges.", ExtendedText.DecodeDisplayText(first));
        gate.Stage = 'C';
        byte[]? second = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(second);
        Assert.Equal("Place a total of 19 bridges.", ExtendedText.DecodeDisplayText(second));
        Assert.NotEqual(first, second);
    }

    /// <summary>예약 잠금이 있으면 대기 문구로 바뀌고 풀리면 단계 문구로 돌아온다.</summary>
    [Fact]
    public void LockFramesShowsWaitingThenStage()
    {
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 1, Stage = 'B', LockFrames = 10 };
        byte[]? waiting = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(waiting);
        Assert.Equal(TutorialObjectiveCatalog.WaitingKey, ExtendedText.DecodeDisplayText(waiting));
        gate.LockFrames = 0;
        byte[]? staged = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(staged);
        Assert.Equal("Place a total of 8 bridges.", ExtendedText.DecodeDisplayText(staged));
    }

    /// <summary>지정 단계의 타이머만 대기 문구로 바꾸고 다른 단계·타이머 없음은 단계 문구를 유지한다.</summary>
    [Fact]
    public void TimerWaitOnlyForDesignatedStages()
    {
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 2, Stage = 'F', LockFrames = 0, TimerSeconds = 4 };
        Assert.Equal(TutorialObjectiveCatalog.WaitingKey, ExtendedText.DecodeDisplayText(TutorialObjectiveFrame.TryResolve("tutorial2", gate, 0, Table())!));
        gate.Stage = 'C';
        Assert.Equal(TutorialObjectiveCatalog.Find(2, 'C'), ExtendedText.DecodeDisplayText(TutorialObjectiveFrame.TryResolve("tutorial2", gate, 0, Table())!));
        gate.TutorialNumber = 5; gate.Stage = 'C';
        Assert.Equal(TutorialObjectiveCatalog.WaitingKey, ExtendedText.DecodeDisplayText(TutorialObjectiveFrame.TryResolve("tutorial5", gate, 0, Table())!));
        gate.TimerSeconds = 0;
        Assert.Equal(TutorialObjectiveCatalog.Find(5, 'C'), ExtendedText.DecodeDisplayText(TutorialObjectiveFrame.TryResolve("tutorial5", gate, 0, Table())!));
    }

    /// <summary>비공식 이름·편집·데모·미시작·범위 밖 번호는 표시하지 않는다.</summary>
    [Fact]
    public void NonTutorialGuardsReturnNull()
    {
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 1, Stage = 'B' };
        Assert.Null(TutorialObjectiveFrame.TryResolve("other1", gate, 0, Table()));
        Assert.Null(TutorialObjectiveFrame.TryResolve("tutorial1", gate, 1, Table()));
        gate.Demo = 1; Assert.Null(TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table())); gate.Demo = 0;
        gate.Started = 0; Assert.Null(TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table())); gate.Started = 1;
        gate.TutorialNumber = 7; Assert.Null(TutorialObjectiveFrame.TryResolve("tutorial7", gate, 0, Table()));
    }

    /// <summary>실제 번역표의 한국어 문구가 표시 바이트까지 이어진다.</summary>
    [Fact]
    public void KoreanTableTranslationReachesDisplayBytes()
    {
        XlatTable table = XlatTable.Parse("*\nPlace a total of 8 bridges.\n---\n다리 8개 건설\n===\n");
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 1, Stage = 'B', LockFrames = 0 };
        byte[]? bytes = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, text => table.Translate(text));
        Assert.NotNull(bytes);
        Assert.Equal("다리 8개 건설", ExtendedText.DecodeDisplayText(bytes));
    }

    /// <summary>판정→번역→동기화 결선에서 단계·대기 전환이 노드에 반영된다.</summary>
    [Fact]
    public void ResolveToSyncReflectsStageAndWaiting()
    {
        Netstorm.Client.Display.BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        var viewport = new ScreenRect(0, 0, 800, 600);
        var gate = new MissionFrameGateState { Started = 1, TutorialNumber = 1, Stage = 'B', LockFrames = 0 };
        byte[]? staged = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(staged);
        gump.Sync(fake.Hosts(), 9, font, staged, viewport, 3, 4);
        Assert.Equal(staged, gump.Text());
        Assert.Single(fake.Created);
        gate.LockFrames = 10;
        byte[]? waiting = TutorialObjectiveFrame.TryResolve("tutorial1", gate, 0, Table());
        Assert.NotNull(waiting); Assert.NotEqual(staged, waiting);
        gump.Sync(fake.Hosts(), 9, font, waiting, viewport, 3, 4);
        Assert.Equal(waiting, gump.Text());
        Assert.Equal(2, fake.Created.Count);
        Assert.Single(fake.DisplayOnly);
    }
}
