using Tl;
using Tl.Unity;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Playback = Tl.Unity.Playback;

namespace TlPacks.Motion
{
    struct MotionKinds
    {
        public const int Count = 5;

        public int Move, Step, Yaw, Scale, Tint;

        public readonly int this[int kind] => kind switch { 0 => Move, 1 => Step, 2 => Yaw, 3 => Scale, _ => Tint };

        public static int PartOf(int kind) => kind < 2 ? 0 : kind - 1;

        public static MotionKinds In(in KindIndex index) => new MotionKinds
        {
            Move = Find(in index, Tl.Pack.Motion.MotionPositionKind.Id),
            Step = Find(in index, Tl.Pack.Motion.MotionStepKind.Id),
            Yaw = Find(in index, Tl.Pack.Motion.MotionYawKind.Id),
            Scale = Find(in index, Tl.Pack.Motion.MotionScaleKind.Id),
            Tint = Find(in index, Tl.Pack.Motion.MotionTintKind.Id)
        };

        static int Find(in KindIndex index, int id)
        {
            var kind = index.KindOf(id);
            return (uint)kind < 64u && (index.SpanKinds >> kind & 1ul) != 0 ? kind : -1;
        }
    }

    struct MotionSamples
    {
        public uint4 First, Next;
        public bool4 Plays, Changes;
        public bool Moves, Steps;
        public bool AnyForward, AnyBackward;

        KindIndex index;
        MotionKinds kinds;
        uint4 lowSpans, highSpans;
        bool4 groupPlays, groupChanges;
        int id, low, high;
        bool isOpen;
        bool isBackward;

        public MotionSamples(in KindIndex index, in MotionKinds kinds) : this() => (this.index, this.kinds) = (index, kinds);

        public readonly bool GoesBack => AnyBackward && !AnyForward;

        public void Add(int slot, ushort timeline, ushort tick, bool back, uint kindsPlayed)
        {
            var spans = Spans(timeline, tick, kindsPlayed);
            var now = slot | timeline << 8;
            if (isOpen && (now != id || back != isBackward)) Close();
            if (!isOpen)
            {
                (isOpen, id, isBackward) = (true, now, back);
                (low, high) = (tick, tick);
                (lowSpans, highSpans) = (spans, spans);
                (groupPlays, groupChanges) = (spans != 0u, false);
                return;
            }
            groupPlays |= spans != 0u;
            groupChanges |= spans != lowSpans | tick != (back ? low - 1 : high + 1);
            if (back) (low, lowSpans) = (tick, spans);
            else (high, highSpans) = (tick, spans);
        }

        public void Close()
        {
            if (!isOpen) return;
            isOpen = false;
            if (!math.any(groupPlays)) return;
            AnyBackward |= isBackward;
            AnyForward |= !isBackward;
            Plays |= groupPlays;
            Changes |= groupPlays & groupChanges;
            First = math.select(First, Mix(First, lowSpans, (uint)id, (uint)low), groupPlays);
            Next = math.select(Next, Mix(Next, highSpans, (uint)id, (uint)high + 1), groupPlays);
        }

        uint4 Spans(ushort timeline, int tick, uint kindsPlayed)
        {
            var spans = default(uint4);
            for (var kind = 0; kind < MotionKinds.Count; kind++)
            {
                if ((kindsPlayed >> kind & 1) == 0) continue;
                var found = PlayingAt(timeline, tick, kinds[kind]);
                if (found == 0) continue;
                var part = MotionKinds.PartOf(kind);
                spans[part] = spans[part] * 31u + found + (uint)kind | 1u;
                Moves |= kind == 0;
                Steps |= kind == 1;
            }
            return spans;
        }

        readonly unsafe uint PlayingAt(ushort timeline, int tick, int kind)
        {
            var cell = index.Score.CellOf(timeline, tick, kind);
            if (cell < 0) return 0;
            var sum = 0u;
            for (var i = index.Score.Start[cell]; i < index.Score.Start[cell + 1]; i++)
                sum = (sum ^ (uint)(index.Score.Spans[i].Window << 8 | index.Score.Spans[i].Ordinal) + 1u) * 16777619u;
            return sum | (sum == 0 && index.Score.Start[cell] != index.Score.Start[cell + 1] ? 1u : 0u);
        }

        static uint4 Mix(uint4 sum, uint4 spans, uint id, uint tick)
        {
            sum = (sum ^ spans) * 16777619u;
            sum = (sum ^ id ^ sum >> 15) * 2246822519u;
            return (sum ^ tick ^ sum >> 13) * 3266489917u;
        }
    }
}
