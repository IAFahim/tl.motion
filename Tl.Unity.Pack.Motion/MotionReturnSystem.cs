using Tl.Pack.Motion;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
#if TL_URP
using Unity.Collections.LowLevel.Unsafe;
using Unity.Rendering;
#endif
using Unity.Transforms;

namespace TlPacks.Motion
{
    [BurstCompile]
    [UpdateInGroup(typeof(global::Tl.TlSimulationGroup), OrderLast = true)]
    [UpdateBefore(typeof(MotionPresentationSystem))]
    partial struct MotionReturnSystem : ISystem
    {
        EntityQuery _players;
        ReturnMotion _job;

        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            _players = new EntityQueryBuilder(Allocator.Temp).WithAllRW<MotionMemory, MotionBefore>().WithAllRW<MotionStepped, MotionColored>().Build(ref state);
            _job.Create(ref state);
            state.RequireForUpdate(_players);
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            _job.Update(ref state);
            state.Dependency = _job.ScheduleParallel(_players, state.Dependency);
        }
    }

    [BurstCompile]
    struct ReturnMotion : IJobChunk
    {
        ComponentTypeHandle<MotionMemory> _memories;
        BufferTypeHandle<MotionBefore> _befores;
        BufferTypeHandle<MotionStepped> _steppeds;
        BufferTypeHandle<MotionColored> _coloreds;
        ComponentTypeHandle<Pose> _poses;
        ComponentTypeHandle<Tint> _tints;
        ComponentTypeHandle<LocalTransform> _transforms;
        ComponentTypeHandle<SpinOnTopOfRest> _spins;
        ComponentTypeHandle<PostTransformMatrix> _matrices;
#if TL_URP
        [NativeDisableParallelForRestriction] ComponentLookup<URPMaterialPropertyBaseColor> _colors;
#endif

        public void Create(ref SystemState state)
        {
            _memories = state.GetComponentTypeHandle<MotionMemory>(false);
            _befores = state.GetBufferTypeHandle<MotionBefore>(false);
            _steppeds = state.GetBufferTypeHandle<MotionStepped>(false);
            _coloreds = state.GetBufferTypeHandle<MotionColored>(false);
            _poses = state.GetComponentTypeHandle<Pose>(false);
            _tints = state.GetComponentTypeHandle<Tint>(false);
            _transforms = state.GetComponentTypeHandle<LocalTransform>(false);
            _spins = state.GetComponentTypeHandle<SpinOnTopOfRest>(false);
            _matrices = state.GetComponentTypeHandle<PostTransformMatrix>(false);
#if TL_URP
            _colors = state.GetComponentLookup<URPMaterialPropertyBaseColor>(false);
#endif
        }

        public void Update(ref SystemState state)
        {
            _memories.Update(ref state);
            _befores.Update(ref state);
            _steppeds.Update(ref state);
            _coloreds.Update(ref state);
            _poses.Update(ref state);
            _tints.Update(ref state);
            _transforms.Update(ref state);
            _spins.Update(ref state);
            _matrices.Update(ref state);
#if TL_URP
            _colors.Update(ref state);
#endif
        }

        public unsafe void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
        {
            var first = 0;
            var seen = chunk.GetComponentDataPtrRO(ref _memories);
            while (first < chunk.Count && !seen[first].GoesBack) first++;
            if (first == chunk.Count) return;
            var memories = chunk.GetNativeArray(ref _memories);
            var befores = chunk.GetBufferAccessor(ref _befores);
            var steppeds = chunk.GetBufferAccessor(ref _steppeds);
            var coloreds = chunk.GetBufferAccessor(ref _coloreds);
            var poses = chunk.GetNativeArray(ref _poses);
            var tints = chunk.GetNativeArray(ref _tints);
            var transforms = chunk.GetNativeArray(ref _transforms);
            var spins = chunk.GetNativeArray(ref _spins);
            var matrices = chunk.GetNativeArray(ref _matrices);
            for (var row = first; row < chunk.Count; row++)
            {
                var memory = memories[row];
                if (!memory.GoesBack) continue;
                memory.GoesBack = false;
                memories[row] = memory;
                for (var all = befores[row]; all.Length != 0 && all[all.Length - 1].Step >= memory.Steps; all.RemoveAt(all.Length - 1))
                    PutBack(all[all.Length - 1], row, poses, tints, transforms, spins, matrices);
                for (var all = steppeds[row]; all.Length != 0 && all[all.Length - 1].Step >= memory.Steps; all.RemoveAt(all.Length - 1))
                {
                    var pose = poses[row];
                    pose.Position = all[all.Length - 1].Position;
                    poses[row] = pose;
                }
                for (var all = coloreds[row]; all.Length != 0 && all[all.Length - 1].Step >= memory.Steps; all.RemoveAt(all.Length - 1))
                {
#if TL_URP
                    var was = all[all.Length - 1];
                    if (_colors.HasComponent(was.Renderer)) _colors[was.Renderer] = new URPMaterialPropertyBaseColor { Value = was.Color };
#endif
                }
            }
        }

        static void PutBack(in MotionBefore before, int row, NativeArray<Pose> poses, NativeArray<Tint> tints, NativeArray<LocalTransform> transforms, NativeArray<SpinOnTopOfRest> spins, NativeArray<PostTransformMatrix> matrices)
        {
            switch (before.What)
            {
                case MotionWas.Position:
                {
                    var pose = poses[row];
                    (pose.Position, pose.Has) = (before.Position, (byte)(pose.Has & ~1 | before.Has));
                    poses[row] = pose;
                    if (transforms.Length != 0)
                    {
                        var transform = transforms[row];
                        transform.Position = before.ShownPosition;
                        transforms[row] = transform;
                    }
                    if (spins.Length == 0) return;
                    var spin = spins[row];
                    (spin.OffsetTaken, spin.PreviousPosition, spin.PositionOffset) = (before.Taken, before.PreviousPosition, before.PositionOffset);
                    spin.PutBack |= 1;
                    spins[row] = spin;
                    return;
                }
                case MotionWas.Yaw:
                {
                    var pose = poses[row];
                    (pose.Yaw, pose.Has) = (before.Yaw, (byte)(pose.Has & ~4 | before.Has));
                    poses[row] = pose;
                    if (transforms.Length != 0)
                    {
                        var transform = transforms[row];
                        transform.Rotation = before.ShownRotation;
                        transforms[row] = transform;
                    }
                    if (spins.Length == 0) return;
                    var spin = spins[row];
                    (spin.RestTaken, spin.LastShownYaw, spin.RestRotation) = (before.Taken, before.LastShownYaw, before.RestRotation);
                    spin.PutBack |= 2;
                    spins[row] = spin;
                    return;
                }
                case MotionWas.Scale:
                {
                    var pose = poses[row];
                    (pose.Scale, pose.Has) = (before.Scale, (byte)(pose.Has & ~2 | before.Has));
                    poses[row] = pose;
                    return;
                }
                case MotionWas.Tint:
                    tints[row] = new Tint { Color = before.Color, Has = before.Has };
                    return;
                default:
                {
                    if (matrices.Length == 0) return;
                    var matrix = matrices[row];
                    if (before.What == MotionWas.MatrixStart) (matrix.Value.c0, matrix.Value.c1) = (before.ColumnA, before.ColumnB);
                    else (matrix.Value.c2, matrix.Value.c3) = (before.ColumnA, before.ColumnB);
                    matrices[row] = matrix;
                    return;
                }
            }
        }
    }
}
