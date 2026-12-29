using Unity.Entities;
using Unity.Mathematics;

namespace TlPacks.Motion
{
    [UnityEngine.Scripting.Preserve]
    internal sealed class MotionRewind : Tl.Unity.IKindModule
    {
        public void Register(Tl.Unity.KindRegistry registry)
        {
            registry.RewindCompanions.Add((typeof(Tl.Pack.Motion.Pose), typeof(Unity.Transforms.LocalTransform)));
            registry.RewindCompanions.Add((typeof(Tl.Pack.Motion.Pose), typeof(SpinOnTopOfRest)));
            foreach (var column in new[] { typeof(Tl.Pack.Motion.Pose), typeof(Tl.Pack.Motion.Tint) })
                foreach (var companion in new[] { typeof(MotionMemory), typeof(MotionBefore), typeof(MotionStepped), typeof(MotionColored) })
                    registry.RewindCompanions.Add((column, companion));
        }
    }

    public struct SpinOnTopOfRest : IComponentData
    {
        public quaternion RestRotation;
        public float LastShownYaw;
        public byte RestTaken;
        internal byte OffsetTaken;
        internal byte PutBack;
        internal float3 PreviousPosition;
        internal float3 PositionOffset;
    }

    [InternalBufferCapacity(2)]
    public struct TintedChildRenderer : IBufferElementData
    {
        public Entity Renderer;
    }
}
