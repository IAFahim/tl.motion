using Tl.Pack.Motion;
using Tl.Unity;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
#if TL_URP
using Unity.Rendering;
#endif
using Unity.Transforms;
using KindScore = Tl.KindScore;
using PlaybackFlags = Tl.PlaybackFlags;

namespace TlPacks.Motion
{
    [BurstCompile]
    [UpdateInGroup(typeof(global::Tl.TlSimulationGroup))]
    [UpdateAfter(typeof(TimelineSimulationGroup))]
    [UpdateBefore(typeof(TlFeedGroup))]
    partial struct MotionRememberSystem : ISystem
    {
        EntityQuery _without;
        EntityQuery _players;
        EntityQuery _libraries;
        EntityQuery _denses;
        RememberMotion _job;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _without = new EntityQueryBuilder(Allocator.Temp).WithAll<Playback>().WithAny<Pose, Tint>().WithNone<MotionMemory>().Build(ref state);
            _players = new EntityQueryBuilder(Allocator.Temp).WithAllRW<MotionMemory, MotionBefore>().WithAllRW<MotionStepped, MotionColored>().WithAll<Playback>().Build(ref state);
            _libraries = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineLibrary, TimelineStep>().Build(ref state);
            _denses = new EntityQueryBuilder(Allocator.Temp).WithAll<TimelineDense>().WithOptions(EntityQueryOptions.IncludeSystems).Build(ref state);
            _job.Create(ref state);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            if (!_without.IsEmptyIgnoreFilter)
                state.EntityManager.AddComponent(_without, new ComponentTypeSet(ComponentType.ReadWrite<MotionMemory>(), ComponentType.ReadWrite<MotionBefore>(), ComponentType.ReadWrite<MotionStepped>(), ComponentType.ReadWrite<MotionColored>()));
            if (_players.IsEmptyIgnoreFilter || _libraries.CalculateEntityCount() != 1) return;
            var index = _libraries.GetSingleton<TimelineLibrary>().Kinds;
            if (index.KindCount == 0) return;
            _job.Update(ref state);
            _job.Index = index;
            _job.Kinds = MotionKinds.In(in index);
            _job.Dense = _denses.CalculateEntityCount() == 1 ? _denses.GetSingleton<TimelineDense>() : default;
            _job.IsForward = _libraries.GetSingleton<TimelineStep>().Forward;
            state.Dependency = _job.ScheduleParallel(_players, state.Dependency);
        }
    }

    [BurstCompile]
    struct RememberMotion : IJobChunk
    {
        ComponentTypeHandle<MotionMemory> _memories;
        BufferTypeHandle<MotionBefore> _befores;
        BufferTypeHandle<MotionStepped> _steppeds;
        BufferTypeHandle<MotionColored> _coloreds;
        [ReadOnly] EntityTypeHandle _entities;
        [ReadOnly] ComponentTypeHandle<Pose> _poses;
        [ReadOnly] ComponentTypeHandle<Tint> _tints;
        [ReadOnly] ComponentTypeHandle<LocalTransform> _transforms;
        [ReadOnly] ComponentTypeHandle<SpinOnTopOfRest> _spins;
        [ReadOnly] ComponentTypeHandle<PostTransformMatrix> _matrices;
        [ReadOnly] ComponentTypeHandle<TimelinePlaying> _playing;
        [ReadOnly] ComponentTypeHandle<TimelineClock> _clocks;
        [ReadOnly] BufferTypeHandle<Playback> _playbacks;
        [ReadOnly] BufferTypeHandle<PlaybackCrossing> _crossings;
        [ReadOnly] ComponentTypeHandle<MotionPositionEnabled> _moveOn;
        [ReadOnly] ComponentTypeHandle<MotionStepEnabled> _stepOn;
        [ReadOnly] ComponentTypeHandle<MotionYawEnabled> _yawOn;
        [ReadOnly] ComponentTypeHandle<MotionScaleEnabled> _scaleOn;
        [ReadOnly] ComponentTypeHandle<MotionTintEnabled> _tintOn;
#if TL_URP
        [ReadOnly] BufferTypeHandle<TintedChildRenderer> _renderers;
        [ReadOnly] ComponentLookup<URPMaterialPropertyBaseColor> _colors;
#endif
        [Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public KindIndex Index;
        [Unity.Collections.LowLevel.Unsafe.NativeDisableUnsafePtrRestriction] public TimelineDense Dense;
        public MotionKinds Kinds;
        public bool IsForward;

        public void Create(ref SystemState state)
        {
            _memories = state.GetComponentTypeHandle<MotionMemory>(false);
            _befores = state.GetBufferTypeHandle<MotionBefore>(false);
            _steppeds = state.GetBufferTypeHandle<MotionStepped>(false);
            _coloreds = state.GetBufferTypeHandle<MotionColored>(false);
            _entities = state.GetEntityTypeHandle();
            _poses = state.GetComponentTypeHandle<Pose>(true);
            _tints = state.GetComponentTypeHandle<Tint>(true);
            _transforms = state.GetComponentTypeHandle<LocalTransform>(true);
            _spins = state.GetComponentTypeHandle<SpinOnTopOfRest>(true);
            _matrices = state.GetComponentTypeHandle<PostTransformMatrix>(true);
            _playing = state.GetComponentTypeHandle<TimelinePlaying>(true);
            _clocks = state.GetComponentTypeHandle<TimelineClock>(true);
            _playbacks = state.GetBufferTypeHandle<Playback>(true);
            _crossings = state.GetBufferTypeHandle<PlaybackCrossing>(true);
            _moveOn = state.GetComponentTypeHandle<MotionPositionEnabled>(true);
            _stepOn = state.GetComponentTypeHandle<MotionStepEnabled>(true);
            _yawOn = state.GetComponentTypeHandle<MotionYawEnabled>(true);
            _scaleOn = state.GetComponentTypeHandle<MotionScaleEnabled>(true);
            _tintOn = state.GetComponentTypeHandle<MotionTintEnabled>(true);
#if TL_URP
            _renderers = state.GetBufferTypeHandle<TintedChildRenderer>(true);
            _colors = state.GetComponentLookup<URPMaterialPropertyBaseColor>(true);
#endif
        }

        public void Update(ref SystemState state)
        {
            _memories.Update(ref state);
            _befores.Update(ref state);
            _steppeds.Update(ref state);
            _coloreds.Update(ref state);
            _entities.Update(ref state);
            _poses.Update(ref state);
            _tints.Update(ref state);
            _transforms.Update(ref state);
            _spins.Update(ref state);
            _matrices.Update(ref state);
            _playing.Update(ref state);
            _clocks.Update(ref state);
            _playbacks.Update(ref state);
            _crossings.Update(ref state);
            _moveOn.Update(ref state);
            _stepOn.Update(ref state);
            _yawOn.Update(ref state);
            _scaleOn.Update(ref state);
            _tintOn.Update(ref state);
#if TL_URP
            _renderers.Update(ref state);
            _colors.Update(ref state);
#endif
        }

        struct Played
        {
            public Rows128 Move, Step, Yaw, Scale, Tint;

            public readonly bool Any => Move.Any || Step.Any || Yaw.Any || Scale.Any || Tint.Any;

            public readonly uint At(int row) => Move.At(row) | Step.At(row) << 1 | Yaw.At(row) << 2 | Scale.At(row) << 3 | Tint.At(row) << 4;
        }

        struct Rows128
        {
            public ulong Low, High;

            public Rows128(v128 on) => (Low, High) = (on.ULong0, on.ULong1);

            public readonly bool Any => (Low | High) != 0;

            public readonly uint At(int row) => (uint)((row < 64 ? Low : High) >> (row & 63)) & 1u;
        }

        static Rows128 Which<TOn>(in ArchetypeChunk chunk, int kind, ref ComponentTypeHandle<TOn> on)
            where TOn : unmanaged, IComponentData, IEnableableComponent
            => kind < 0 || !chunk.Has(ref on) ? default : new Rows128(chunk.GetEnableableBits(ref on));

        public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var played = new Played
            {
                Move = Which(chunk, Kinds.Move, ref _moveOn),
                Step = Which(chunk, Kinds.Step, ref _stepOn),
                Yaw = Which(chunk, Kinds.Yaw, ref _yawOn),
                Scale = Which(chunk, Kinds.Scale, ref _scaleOn),
                Tint = Which(chunk, Kinds.Tint, ref _tintOn)
            };
            if (!played.Any) return;
            var isSampled = Index.AnySampled && chunk.Has(ref _playing) && chunk.Has(ref _crossings);
            var playing = isSampled ? new Rows128(chunk.GetEnableableBits(ref _playing)) : default;
            var rows = new Rows
            {
                Entities = chunk.GetNativeArray(_entities),
                Befores = chunk.GetBufferAccessor(ref _befores),
                Steppeds = chunk.GetBufferAccessor(ref _steppeds),
                Coloreds = chunk.GetBufferAccessor(ref _coloreds),
                Poses = chunk.GetNativeArray(ref _poses),
                Tints = chunk.GetNativeArray(ref _tints),
                Transforms = chunk.GetNativeArray(ref _transforms),
                Spins = chunk.GetNativeArray(ref _spins),
                Matrices = chunk.GetNativeArray(ref _matrices),
#if TL_URP
                Renderers = chunk.GetBufferAccessorRO(ref _renderers),
                Colors = _colors
#endif
            };
            var memories = chunk.GetNativeArray(ref _memories);
            var playbacks = chunk.GetBufferAccessorRO(ref _playbacks);
            var clocks = chunk.GetNativeArray(ref _clocks);
            var copies = isSampled ? chunk.GetNativeArray(ref _playing) : default;
            var crossings = isSampled ? chunk.GetBufferAccessorRO(ref _crossings) : default;
            for (var row = 0; row < chunk.Count; row++)
            {
                var samples = new MotionSamples(in Index, in Kinds);
                var kinds = played.At(row);
                if (kinds == 0) continue;
                var slots = playbacks[row];
                var clock = clocks.Length != 0 ? clocks[row].Value : (ushort)0;
                for (var i = 0; i < slots.Length; i++)
                {
                    var slot = slots[i];
                    if (slot.Timeline != 0 && slot.Rate == 0 && IsPlayed(slot.Flags))
                        samples.Add(i, slot.Timeline, Dense.TickAt(slots, i, clock), IsBackward(slot.Flags), kinds);
                }
                if (playing.At(row) != 0)
                {
                    var all = crossings[row];
                    var count = math.min((int)copies[row].Copies, all.Length);
                    for (var i = 0; i < count; i++)
                    {
                        var sample = all[i].Value;
                        if (sample.Timeline != 0 && IsPlayed(sample.Flags))
                            samples.Add(sample.Slot, sample.Timeline, sample.Tick, IsBackward(sample.Flags), kinds);
                    }
                }
                samples.Close();
                if (!math.any(samples.Plays)) continue;
                var memory = memories[row];
                if (samples.GoesBack) rows.GoBack(row, ref memory, in samples);
                else rows.Remember(row, ref memory, in samples);
                memories[row] = memory;
            }
        }

        static bool IsPlayed(PlaybackFlags flags) => KindScore.Listed(flags) && (flags & PlaybackFlags.Paused) == 0;

        readonly bool IsBackward(PlaybackFlags flags) => (flags & PlaybackFlags.Reverse) != 0 == IsForward;

        struct Rows
        {
            public NativeArray<Entity> Entities;
            public BufferAccessor<MotionBefore> Befores;
            public BufferAccessor<MotionStepped> Steppeds;
            public BufferAccessor<MotionColored> Coloreds;
            public NativeArray<Pose> Poses;
            public NativeArray<Tint> Tints;
            public NativeArray<LocalTransform> Transforms;
            public NativeArray<SpinOnTopOfRest> Spins;
            public NativeArray<PostTransformMatrix> Matrices;
#if TL_URP
            public BufferAccessor<TintedChildRenderer> Renderers;
            public ComponentLookup<URPMaterialPropertyBaseColor> Colors;
#endif

            public void GoBack(int row, ref MotionMemory memory, in MotionSamples samples)
            {
                memory.Steps--;
                memory.GoesBack = true;
                memory.Next = math.select(memory.Next, samples.First, samples.Plays);
                var befores = Befores[row];
                for (var i = befores.Length - 1; i >= 0 && befores[i].Step >= memory.Steps; i--)
                {
                    var before = befores[i];
                    var part = before.What < MotionWas.MatrixStart ? (int)before.What : (int)MotionPart.Scale;
                    if (before.Step != memory.Steps || !samples.Plays[part] || before.First != samples.First[part]) befores.RemoveAt(i);
                    else memory.Next[part] = before.Next;
                }
                var steppeds = Steppeds[row];
                for (var i = steppeds.Length - 1; i >= 0 && steppeds[i].Step >= memory.Steps; i--)
                    if (steppeds[i].Step != memory.Steps || steppeds[i].First != samples.First.x) steppeds.RemoveAt(i);
                var coloreds = Coloreds[row];
                for (var i = coloreds.Length - 1; i >= 0 && coloreds[i].Step >= memory.Steps; i--)
                    if (coloreds[i].Step != memory.Steps || coloreds[i].First != samples.First.w) coloreds.RemoveAt(i);
            }

            public void Remember(int row, ref MotionMemory memory, in MotionSamples samples)
            {
                var befores = Befores[row];
                while (befores.Length != 0 && befores[befores.Length - 1].Step >= memory.Steps) befores.RemoveAt(befores.Length - 1);
                var steppeds = Steppeds[row];
                while (steppeds.Length != 0 && steppeds[steppeds.Length - 1].Step >= memory.Steps) steppeds.RemoveAt(steppeds.Length - 1);
                var isNew = samples.Plays & (samples.Changes | samples.First != memory.Next | samples.AnyBackward);
                isNew.x |= samples.Steps && !samples.Moves && Spins.Length != 0 && Spins[row].OffsetTaken == 0;
                var before = new MotionBefore { Step = memory.Steps };
                if (isNew.x) Add(befores, Position(row, before, in memory, in samples));
                else if (samples.Steps) Add(steppeds, new MotionStepped { Position = Poses[row].Position, Step = memory.Steps, First = samples.First.x });
                if (isNew.y) Add(befores, Yaw(row, before, in memory, in samples));
                if (isNew.z) AddScale(row, befores, before, in memory, in samples);
                if (isNew.w) AddTint(row, befores, before, in memory, in samples);
                memory.Next = math.select(memory.Next, samples.Next, samples.Plays);
                memory.Steps++;
            }

            static void Add(DynamicBuffer<MotionBefore> befores, in MotionBefore before)
            {
                if (befores.Length == MotionBefore.Most) befores.RemoveRange(0, MotionBefore.Most / 4);
                befores.Add(before);
            }

            static void Add(DynamicBuffer<MotionStepped> steppeds, in MotionStepped stepped)
            {
                if (steppeds.Length == MotionStepped.Most) steppeds.RemoveRange(0, MotionStepped.Most / 4);
                steppeds.Add(stepped);
            }

            MotionBefore Position(int row, MotionBefore before, in MotionMemory memory, in MotionSamples samples)
            {
                var pose = Poses[row];
                (before.What, before.First, before.Next) = (MotionWas.Position, samples.First.x, memory.Next.x);
                (before.Has, before.Position) = ((byte)(pose.Has & 1), pose.Position);
                if (Transforms.Length != 0) before.ShownPosition = Transforms[row].Position;
                if (Spins.Length == 0) return before;
                var spin = Spins[row];
                (before.Taken, before.PreviousPosition, before.PositionOffset) = (spin.OffsetTaken, spin.PreviousPosition, spin.PositionOffset);
                return before;
            }

            MotionBefore Yaw(int row, MotionBefore before, in MotionMemory memory, in MotionSamples samples)
            {
                var pose = Poses[row];
                (before.What, before.First, before.Next) = (MotionWas.Yaw, samples.First.y, memory.Next.y);
                (before.Has, before.Yaw) = ((byte)(pose.Has & 4), pose.Yaw);
                if (Transforms.Length != 0) before.ShownRotation = Transforms[row].Rotation;
                if (Spins.Length == 0) return before;
                var spin = Spins[row];
                (before.Taken, before.LastShownYaw, before.RestRotation) = (spin.RestTaken, spin.LastShownYaw, spin.RestRotation);
                return before;
            }

            void AddScale(int row, DynamicBuffer<MotionBefore> befores, MotionBefore before, in MotionMemory memory, in MotionSamples samples)
            {
                var pose = Poses[row];
                (before.First, before.Next, before.Has) = (samples.First.z, memory.Next.z, (byte)(pose.Has & 2));
                if (before.Has == 0 && Matrices.Length != 0)
                {
                    var matrix = Matrices[row].Value;
                    (before.What, before.ColumnA, before.ColumnB) = (MotionWas.MatrixStart, matrix.c0, matrix.c1);
                    Add(befores, before);
                    (before.What, before.ColumnA, before.ColumnB) = (MotionWas.MatrixEnd, matrix.c2, matrix.c3);
                    Add(befores, before);
                }
                (before.What, before.Scale) = (MotionWas.Scale, pose.Scale);
                Add(befores, before);
            }

            void AddTint(int row, DynamicBuffer<MotionBefore> befores, MotionBefore before, in MotionMemory memory, in MotionSamples samples)
            {
                var tint = Tints[row];
                (before.What, before.First, before.Next) = (MotionWas.Tint, samples.First.w, memory.Next.w);
                (before.Has, before.Color) = (tint.Has, tint.Color);
                Add(befores, before);
#if TL_URP
                if (tint.Has != 0) return;
                var coloreds = Coloreds[row];
                coloreds.Clear();
                AddColor(coloreds, Entities[row], memory.Steps, samples.First.w);
                if (Renderers.Length == 0) return;
                foreach (var child in Renderers[row]) AddColor(coloreds, child.Renderer, memory.Steps, samples.First.w);
#endif
            }

#if TL_URP
            void AddColor(DynamicBuffer<MotionColored> coloreds, Entity renderer, int step, uint first)
            {
                if (Colors.TryGetComponent(renderer, out var color)) coloreds.Add(new MotionColored { Renderer = renderer, Color = color.Value, Step = step, First = first });
            }
#endif
        }
    }
}
