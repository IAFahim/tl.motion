using System.Runtime.CompilerServices;
using Tl.Mathematics;

namespace Tl.Pack.Motion
{
    [System.Serializable]
    public struct Rgba
    {
        public float R;
        public float G;
        public float B;
        public float A;

        public Rgba(float r, float g, float b, float a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Rgba Lerp(Rgba a, Rgba b, float t)
        {
            if (t == 1f) return b;
            if (t == 0f) return a;
            var result = new Rgba(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t);
            return float.IsFinite(((result.R + result.G) + result.B) + result.A) ? result : LerpWide(a, b, t);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static Rgba LerpWide(Rgba a, Rgba b, float t)
            => new Rgba(Ease.LerpScalar(a.R, b.R, t), Ease.LerpScalar(a.G, b.G, t), Ease.LerpScalar(a.B, b.B, t), Ease.LerpScalar(a.A, b.A, t));
    }

    public static class Ease
    {
        internal static float Weight(int within, int length, TlCurve curve, bool isBackward)
        {
            var tick = isBackward && within > 0 ? within - 1 : within;
            return tick >= length - 1 ? 1f : curve.Evaluate(tick / (float)(length - 1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static float LerpScalar(float a, float b, float t)
        {
            var result = a + (b - a) * t;
            return float.IsFinite(result) ? result : LerpOverflow(a, b, t, result);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static float LerpOverflow(float a, float b, float t, float result)
            => float.IsFinite(a) && float.IsFinite(b) ? (float)((double)a + ((double)b - a) * t) : result;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float3 Lerp(float3 a, float3 b, float t)
        {
            if (t == 1f) return b;
            if (t == 0f) return a;
            var result = a + (b - a) * t;
            return float.IsFinite((result.x + result.y) + result.z) ? result : LerpWide(a, b, t);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static float3 LerpWide(float3 a, float3 b, float t)
            => new float3(LerpScalar(a.x, b.x, t), LerpScalar(a.y, b.y, t), LerpScalar(a.z, b.z, t));
    }

    [TlState]
    public partial struct Pose
    {
        public float3 Position;
        public float3 Scale;
        public float Yaw;
        public byte Has;
    }

    [TlState]
    public partial struct Tint
    {
        public Rgba Color;
        public byte Has;
    }

    public struct Placed
    {
        public float3 Value;
        public int Priority;
    }

    [TlClip("Motion/Move")]
    public struct MoveClip
    {
        public float3 From;
        public float3 To;
        [System.ComponentModel.DefaultValue(0f)]
        public TlCurve Ease;
        public int Priority;
    }

    [TlClip("Motion/Step")]
    public struct StepClip
    {
        public float3 By;
        [System.ComponentModel.DefaultValue(0f)]
        public TlCurve Ease;
    }

    [TlClip("Motion/Scale")]
    public struct ScaleClip
    {
        [System.ComponentModel.DefaultValue(1f)]
        public float3 From;
        [System.ComponentModel.DefaultValue(2f)]
        public float3 To;
        [System.ComponentModel.DefaultValue(0f)]
        public TlCurve Ease;
    }

    [TlClip("Motion/Spin")]
    public struct SpinClip
    {
        public float FromYaw;
        [System.ComponentModel.DefaultValue(90f)]
        public float ToYaw;
        [System.ComponentModel.DefaultValue(0f)]
        public TlCurve Ease;
    }

    [TlClip("Motion/Tint")]
    public struct TintClip
    {
        public Rgba From;
        public Rgba To;
        [System.ComponentModel.DefaultValue(0f)]
        public TlCurve Ease;
    }

    [TlKind]
    public struct MotionPosition
    {
        public static void Combine(ref Placed total, in Placed next)
        {
            if (next.Priority >= total.Priority) total = next;
        }

        public static void Apply(in Placed total, ref Pose pose)
        {
            pose.Position = total.Value;
            pose.Has |= 1;
        }
    }

    [TlKind(Order = 1)]
    public struct MotionStep
    {
        public static void Combine(ref float3 total, in float3 next) => total += next;

        public static void Apply(in float3 total, ref Pose pose)
        {
            pose.Position += total;
            pose.Has |= 1;
        }
    }

    [TlKind]
    public struct MotionScale
    {
        public static void Combine(ref float3 total, in float3 next) => total = next;

        public static void Apply(in float3 total, ref Pose pose)
        {
            pose.Scale = total;
            pose.Has |= 2;
        }
    }

    [TlKind]
    public struct MotionYaw
    {
        public static void Combine(ref float total, in float next) => total = next;

        public static void Apply(in float total, ref Pose pose)
        {
            pose.Yaw = total;
            pose.Has |= 4;
        }
    }

    [TlKind]
    public struct MotionTint
    {
        public static void Combine(ref Rgba total, in Rgba next) => total = next;

        public static void Apply(in Rgba total, ref Tint tint)
        {
            tint.Color = total;
            tint.Has = 1;
        }
    }

    public struct MoveTrack : ITlTrack<MoveClip>
    {
        [Feeds(typeof(MotionPosition))]
        public static Placed Evaluate(in TlFrame<MoveClip> frame)
            => new Placed { Value = Ease.Lerp(frame.Clip.From, frame.Clip.To, Ease.Weight(frame.WithinClip, frame.ClipLength, frame.Clip.Ease, frame.IsBackward)), Priority = frame.Clip.Priority };
    }

    public struct StepTrack : ITlTrack<StepClip>
    {
        public static float Along(int within, int length) => length <= 1 ? 1f : (within < 0 ? 0 : within >= length ? length - 1 : within) / (float)(length - 1);

        [Feeds(typeof(MotionStep))]
        public static float3 Evaluate(in TlFrame<StepClip> frame)
        {
            int within = frame.WithinClip;
            float here = frame.Clip.Ease.Evaluate(Along(within, frame.ClipLength));
            float there = frame.Clip.Ease.Evaluate(within == 0 ? 0f : Along(within - 1, frame.ClipLength));
            var delta = here - there;
            if (float.IsInfinity(delta) && float.IsFinite(here) && float.IsFinite(there))
                return StepWide(frame.Clip.By, here, there, frame.Direction);
            return frame.Clip.By * (frame.Direction * delta);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static float3 StepWide(float3 by, float here, float there, int direction)
        {
            var delta = direction * ((double)here - there);
            return new float3((float)(by.x * delta), (float)(by.y * delta), (float)(by.z * delta));
        }
    }

    public struct ScaleTrack : ITlTrack<ScaleClip>
    {
        [Feeds(typeof(MotionScale))]
        public static float3 Evaluate(in TlFrame<ScaleClip> frame) => Ease.Lerp(frame.Clip.From, frame.Clip.To, Ease.Weight(frame.WithinClip, frame.ClipLength, frame.Clip.Ease, frame.IsBackward));
    }

    public struct SpinTrack : ITlTrack<SpinClip>
    {
        [Feeds(typeof(MotionYaw))]
        public static float Evaluate(in TlFrame<SpinClip> frame)
        {
            var weight = Ease.Weight(frame.WithinClip, frame.ClipLength, frame.Clip.Ease, frame.IsBackward);
            if (weight == 1f) return frame.Clip.ToYaw;
            if (weight == 0f) return frame.Clip.FromYaw;
            return Ease.LerpScalar(frame.Clip.FromYaw, frame.Clip.ToYaw, weight);
        }
    }

    public struct TintTrack : ITlTrack<TintClip>
    {
        [Feeds(typeof(MotionTint))]
        public static Rgba Evaluate(in TlFrame<TintClip> frame) => Rgba.Lerp(frame.Clip.From, frame.Clip.To, Ease.Weight(frame.WithinClip, frame.ClipLength, frame.Clip.Ease, frame.IsBackward));
    }
}
