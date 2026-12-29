using System.Runtime.InteropServices;
using Tl.Pack.Motion;
using Unity.Entities;
using Unity.Mathematics;

namespace TlPacks.Motion
{
    struct MotionMemory : IComponentData
    {
        public int Steps;
        public bool GoesBack;
        public uint4 Next;
    }

    enum MotionPart : byte
    {
        Position = 0,
        Yaw = 1,
        Scale = 2,
        Tint = 3
    }

    enum MotionWas : byte
    {
        Position = 0,
        Yaw = 1,
        Scale = 2,
        Tint = 3,
        MatrixStart = 4,
        MatrixEnd = 5
    }

    [InternalBufferCapacity(0)]
    [StructLayout(LayoutKind.Explicit, Size = 64)]
    struct MotionBefore : IBufferElementData
    {
        public const int Most = 512;

        [FieldOffset(0)] public int Step;
        [FieldOffset(4)] public uint First;
        [FieldOffset(8)] public uint Next;
        [FieldOffset(12)] public MotionWas What;
        [FieldOffset(13)] public byte Has;
        [FieldOffset(14)] public byte Taken;

        [FieldOffset(16)] public Tl.Mathematics.float3 Position;
        [FieldOffset(28)] public float3 ShownPosition;
        [FieldOffset(40)] public float3 PreviousPosition;
        [FieldOffset(52)] public float3 PositionOffset;

        [FieldOffset(16)] public float Yaw;
        [FieldOffset(20)] public float LastShownYaw;
        [FieldOffset(24)] public quaternion ShownRotation;
        [FieldOffset(40)] public quaternion RestRotation;

        [FieldOffset(16)] public Tl.Mathematics.float3 Scale;

        [FieldOffset(16)] public Rgba Color;

        [FieldOffset(16)] public float4 ColumnA;
        [FieldOffset(32)] public float4 ColumnB;
    }

    [InternalBufferCapacity(0)]
    struct MotionStepped : IBufferElementData
    {
        public const int Most = 800;

        public Tl.Mathematics.float3 Position;
        public int Step;
        public uint First;
    }

    [InternalBufferCapacity(0)]
    struct MotionColored : IBufferElementData
    {
        public Entity Renderer;
        public float4 Color;
        public int Step;
        public uint First;
    }
}
