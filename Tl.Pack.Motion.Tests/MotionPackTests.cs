using System;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Entities;

namespace Tl.Pack.Motion.Tests
{
    public class MotionPackTests
    {
        const ulong Pinned = 1335420708725243860UL;
        const int Steps = 600;

        static ulong Mix(ulong h, float v) { var s = new global::Tl.TlStateHash { Value = h }; s.Float(v); return s.Value; }

        static ulong Mix(ulong h, in Pose pose, in Tint tint)
        {
            h = Mix(Mix(Mix(h, pose.Position.x), pose.Position.y), pose.Position.z);
            h = Mix(Mix(Mix(h, pose.Scale.x), pose.Scale.y), pose.Scale.z);
            h = Mix(Mix(h, pose.Yaw), pose.Has);
            return Mix(Mix(Mix(Mix(Mix(h, tint.Color.R), tint.Color.G), tint.Color.B), tint.Color.A), tint.Has);
        }

        static global::Tl.TlFrame<T> Interior<T>(T clip, global::Tl.FrameFlags flags) where T : unmanaged
            => new global::Tl.TlFrame<T>(new global::Tl.Frame<global::Tl.TlNoSettings<T>, T>(default, clip, 1, 3, 1, 0, flags));

        [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Strict)]
        struct FiniteInteriorJob : IJob
        {
            public NativeArray<float> Values;
            public float Weight;
            public float NegativeZero;
            public global::Tl.FrameFlags Flags;

            [BurstDiscard]
            static void ManagedOnly(ref int sentinel) { sentinel = 0; }

            public void Execute()
            {
                int sentinel = 1;
                ManagedOnly(ref sentinel);
                Values[0] = sentinel;
                const float lo = -float.MaxValue, hi = float.MaxValue;
                var from = new global::Tl.Mathematics.float3(lo, hi, 4f);
                var to = new global::Tl.Mathematics.float3(hi, lo, 8f);
                var curve = global::Tl.TlCurve.Constant(Weight);
                var move = MoveTrack.Evaluate(Interior(new MoveClip { From = from, To = to, Ease = curve }, Flags)).Value;
                var scale = ScaleTrack.Evaluate(Interior(new ScaleClip { From = from, To = to, Ease = curve }, Flags));
                var yaw = SpinTrack.Evaluate(Interior(new SpinClip { FromYaw = lo, ToYaw = hi, Ease = curve }, Flags));
                var color = TintTrack.Evaluate(Interior(new TintClip { From = new Rgba(lo, hi, 4f, lo), To = new Rgba(hi, lo, 8f, hi), Ease = curve }, Flags));
                Values[1] = move.x; Values[2] = move.y; Values[3] = move.z;
                Values[4] = scale.x; Values[5] = scale.y; Values[6] = scale.z;
                Values[7] = yaw;
                Values[8] = color.R; Values[9] = color.G; Values[10] = color.B; Values[11] = color.A;
                var high = new global::Tl.Mathematics.float3(hi, hi, 4f);
                var same = Ease.Lerp(high, high, Weight);
                Values[12] = same.x; Values[13] = same.y; Values[14] = same.z;
                var mixed = Rgba.Lerp(new Rgba(lo, float.PositiveInfinity, hi, 4f),
                    new Rgba(hi, float.PositiveInfinity, hi, 8f), Weight);
                Values[15] = mixed.R; Values[16] = mixed.G; Values[17] = mixed.B; Values[18] = mixed.A;
                var zeroFrom = new global::Tl.Mathematics.float3(NegativeZero, 0f, NegativeZero);
                var zeroTo = new global::Tl.Mathematics.float3(0f, NegativeZero, 0f);
                var zeroStart = Ease.Lerp(zeroFrom, zeroTo, 0f);
                var zeroEnd = Ease.Lerp(zeroFrom, zeroTo, 1f);
                var zeroFast = Ease.Lerp(zeroFrom, zeroTo, -Weight);
                var zeroWide = Ease.Lerp(new global::Tl.Mathematics.float3(hi, hi, NegativeZero),
                    new global::Tl.Mathematics.float3(hi, hi, 0f), -Weight);
                Values[19] = zeroStart.x; Values[20] = zeroStart.y;
                Values[21] = zeroEnd.x; Values[22] = zeroEnd.y;
                Values[23] = zeroFast.x; Values[24] = zeroFast.y; Values[25] = zeroWide.z;
                var zeroColorFrom = new Rgba(NegativeZero, 0f, 0f, 0f);
                var zeroColorTo = new Rgba(0f, NegativeZero, 0f, 0f);
                var wideColorFrom = new Rgba(NegativeZero, 0f, hi, hi);
                var wideColorTo = new Rgba(0f, NegativeZero, hi, hi);
                var zeroColorFast = Rgba.Lerp(zeroColorFrom, zeroColorTo, -Weight);
                var zeroColorWide = Rgba.Lerp(wideColorFrom, wideColorTo, -Weight);
                Values[26] = Rgba.Lerp(zeroColorFrom, zeroColorTo, 0f).R;
                Values[27] = Rgba.Lerp(zeroColorFrom, zeroColorTo, 1f).G;
                Values[28] = zeroColorFast.R; Values[29] = zeroColorFast.G;
                Values[30] = zeroColorWide.R; Values[31] = zeroColorWide.G;
                Values[32] = SpinTrack.Evaluate(Interior(new SpinClip { FromYaw = NegativeZero, ToYaw = 0f, Ease = global::Tl.TlCurve.Constant(0f) }, Flags));
                Values[33] = SpinTrack.Evaluate(Interior(new SpinClip { FromYaw = 0f, ToYaw = NegativeZero, Ease = global::Tl.TlCurve.Constant(1f) }, Flags));
                Values[34] = SpinTrack.Evaluate(Interior(new SpinClip { FromYaw = NegativeZero, ToYaw = 0f, Ease = global::Tl.TlCurve.Constant(-Weight) }, Flags));
                Values[35] = Ease.Lerp(zeroFrom, zeroTo, Weight).x;
                Values[36] = Rgba.Lerp(wideColorFrom, wideColorTo, Weight).R;
            }
        }

        static void AssertSignedZeros(NativeArray<float> values)
        {
            foreach (int i in new[] { 19, 22, 23, 25, 26, 27, 28, 30, 32, 33, 34 })
                Assert.AreEqual(int.MinValue, BitConverter.SingleToInt32Bits(values[i]), "negative zero lane " + i);
            foreach (int i in new[] { 20, 21, 24, 29, 31, 35, 36 })
                Assert.AreEqual(0, BitConverter.SingleToInt32Bits(values[i]), "positive zero lane " + i);
        }

        [TestCase(0.25f)]
        [TestCase(0.5f)]
        [TestCase(0.75f)]
        public void OppositeFiniteEndpointsGiveFiniteInteriorSamplesInNativeBurst(float weight)
        {
            Assert.IsTrue(BurstCompiler.IsEnabled, "This test requires actual Burst execution.");
            const float lo = -float.MaxValue, hi = float.MaxValue;
            var expected = (float)((double)lo + ((double)hi - lo) * weight);
            var expectedY = (float)((double)hi + ((double)lo - hi) * weight);
            var middle = 4f + 4f * weight;
            using var values = new NativeArray<float>(37, Allocator.TempJob);
            foreach (var flags in new[] { default(global::Tl.FrameFlags), global::Tl.FrameFlags.Reverse })
            {
                var job = new FiniteInteriorJob { Values = values, Weight = weight, NegativeZero = BitConverter.Int32BitsToSingle(int.MinValue), Flags = flags };
                job.Execute();
                Assert.AreEqual(0f, values[0], "Managed negative sentinel.");
                AssertSignedZeros(values);
                job.Schedule().Complete();
                Assert.AreEqual(1f, values[0], "Native Burst sentinel.");
                AssertSignedZeros(values);
                foreach (int i in new[] { 1, 4, 7, 8, 11, 15 })
                    Assert.AreEqual(BitConverter.SingleToInt32Bits(expected), BitConverter.SingleToInt32Bits(values[i]), "lane " + i);
                foreach (int i in new[] { 2, 5, 9 })
                    Assert.AreEqual(BitConverter.SingleToInt32Bits(expectedY), BitConverter.SingleToInt32Bits(values[i]), "lane " + i);
                foreach (int i in new[] { 3, 6, 10, 18 }) Assert.AreEqual(middle, values[i], "lane " + i);
                foreach (int i in new[] { 12, 13, 17 }) Assert.AreEqual(hi, values[i], "lane " + i);
                Assert.AreEqual(4f, values[14]);
                Assert.IsTrue(float.IsNaN(values[16]), "Nonfinite authored control keeps its class.");
            }
        }

        [Test]
        public void ThreeLoopingObjectsGiveTheDotNetHashAndAllocateNothingWarm()
        {
            using var library = global::Tl.Unity.TlLibrary.FromBytes(MotionLibraryBytes.Bytes());
            using var world = new World("TlMotionPack");
            var entities = world.EntityManager;
            library.Publish(entities);
            var tick = world.CreateSystem<global::Tl.Unity.TimelineKindTickSystem>();
            var apply = world.CreateSystem(typeof(global::Tl.Unity.TlKindSystem<>).MakeGenericType(typeof(Pose).Assembly.GetType("Tl.Generated.TlAuto_Tl_Pack_Motion_Jobs", true)));
            var timelines = new ushort[] { 2, 1, 3 };
            var rows = new Entity[3];
            for (var e = 0; e < 3; e++)
            {
                var types = new List<ComponentType> { typeof(global::Tl.Unity.Playback), typeof(global::Tl.Unity.TimelineRequest), typeof(global::Tl.Unity.TimelinePlaying), typeof(Pose), typeof(Tint) };
                types.AddRange(MotionPositionKind.Types);
                types.AddRange(MotionScaleKind.Types);
                types.AddRange(MotionYawKind.Types);
                types.AddRange(MotionTintKind.Types);
                rows[e] = entities.CreateEntity(types.ToArray());
                entities.SetComponentEnabled<global::Tl.Unity.TimelinePlaying>(rows[e], false);
                MotionPositionKind.Init(entities, rows[e]);
                MotionScaleKind.Init(entities, rows[e]);
                MotionYawKind.Init(entities, rows[e]);
                MotionTintKind.Init(entities, rows[e]);
                entities.GetBuffer<global::Tl.Unity.TimelineRequest>(rows[e]).Add(global::Tl.Unity.TimelineRequest.Start(0, timelines[e], 0));
            }
            var h = global::Tl.TlStateHash.Seed;
            long warm = 0;
            for (var s = 0; s < Steps; s++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                tick.Update(world.Unmanaged);
                apply.Update(world.Unmanaged);
                entities.CompleteAllTrackedJobs();
                var delta = GC.GetAllocatedBytesForCurrentThread() - before;
                if (s >= 10) warm += delta;
                for (var e = 0; e < 3; e++)
                    h = Mix(h, entities.GetComponentData<Pose>(rows[e]), entities.GetComponentData<Tint>(rows[e]));
            }
            Assert.AreEqual(5, entities.GetComponentData<Pose>(rows[2]).Has);
            Assert.AreEqual(0L, warm);
            Assert.AreEqual(Pinned, h);
        }
    }
}
