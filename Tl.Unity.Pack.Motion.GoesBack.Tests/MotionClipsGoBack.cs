using Tl;
using Tl.Pack.Motion;
using Tl.Testing;
using Tl.Unity;
using Unity.Entities;
using Unity.Mathematics;
#if TL_URP
using Unity.Rendering;
#endif
using Unity.Transforms;
using Pose = Tl.Pack.Motion.Pose;
using Place = Tl.Mathematics.float3;

namespace TlPacks.Motion.Tests
{
    static class MotionClipsGoBack
    {
        static void Stand(Stage stage) => stage.Entities.SetComponentData(stage.Player, LocalTransform.FromPositionRotationScale(new float3(1.3f, 2.7f, 3.1f), quaternion.Euler(0.3f, 0.7f, 1.1f), 1.7f));

        static TlCurve Rise => TlCurveAuthoring.Sample(UnityEngine.AnimationCurve.EaseInOut(0f, 0f, 1f, 1f));

        static MoveClip Move(float from, float to, int priority = 0) => new MoveClip { From = new Place(from, 0.1f, -from), To = new Place(to, 1.9f, 3.3f), Ease = Rise, Priority = priority };

        static StepClip Step(float by) => new StepClip { By = new Place(by, 0.1f, by / 3f), Ease = Rise };

        static ScaleClip Scale(float from, float to) => new ScaleClip { From = new Place(from, from, 1f), To = new Place(to, 1f, to), Ease = Rise };

        static SpinClip Spin(float from, float to) => new SpinClip { FromYaw = from, ToYaw = to, Ease = Rise };

        static TintClip Tint(float from, float to) => new TintClip { From = new Rgba(from, 0.1f, 1f, 1f), To = new Rgba(to, 0.9f, 0.3f, from), Ease = Rise };

        [GoesBack(typeof(MoveClip), typeof(Pose), typeof(LocalTransform))]
        static void MoveOnce(Stage stage)
        {
            Stand(stage);
            stage.Play(Move(4.1f, 6.3f));
        }

        [GoesBack(typeof(MoveClip), typeof(Pose), typeof(LocalTransform))]
        static void MoveAgainRightAway(Stage stage)
        {
            Stand(stage);
            stage.Play(Move(4.1f, 6.3f), 3, 4).Play(Move(-1.7f, 0.3f), 7, 1).Play(Move(9.9f, 2.3f), 8, 5);
        }

        [GoesBack(typeof(MoveClip), typeof(Pose), typeof(LocalTransform))]
        static void AShortMoveOverALongOne(Stage stage)
        {
            Stand(stage);
            stage.Play(Move(4.1f, 6.3f), 2, 12).Play(Move(-1.7f, 0.3f, 5), 6, 3);
        }

        [GoesBack(typeof(StepClip), typeof(Pose), typeof(LocalTransform))]
        static void StepOnce(Stage stage)
        {
            Stand(stage);
            stage.Play(Step(0.7f));
        }

        [GoesBack(typeof(StepClip), typeof(Pose), typeof(LocalTransform))]
        static void StepsOnTopOfEachOther(Stage stage)
        {
            Stand(stage);
            stage.Play(Step(0.7f), 2, 9).Play(Step(-31.3f), 4, 3).Play(Step(1e-4f), 6, 7);
        }

        [GoesBack(typeof(StepClip), typeof(Pose), typeof(LocalTransform))]
        static void StepBeforeWhileAndAfterAMove(Stage stage)
        {
            Stand(stage);
            stage.Play(Step(0.7f), 1, 14).Play(Move(4.1f, 6.3f), 5, 6);
        }

        [GoesBack(typeof(ScaleClip), typeof(Pose))]
        static void ScaleOnce(Stage stage)
        {
            Stand(stage);
            stage.Play(Scale(2.1f, 3.3f));
        }

        [GoesBack(typeof(ScaleClip), typeof(Pose), typeof(PostTransformMatrix))]
        static void ScaleTheShownMatrix(Stage stage)
        {
            Stand(stage);
            stage.Entities.AddComponentData(stage.Player, new PostTransformMatrix { Value = float4x4.TRS(new float3(0.1f, 0.2f, 0.3f), quaternion.Euler(1f, 2f, 3f), new float3(1.1f, 0.9f, 0.7f)) });
            stage.Keep(buffer => buffer.Keep<PostTransformMatrix>()).Play(Scale(2.1f, 3.3f), 3, 5).Play(Scale(0.1f, 1.3f), 10, 2);
        }

        [GoesBack(typeof(SpinClip), typeof(Pose), typeof(LocalTransform))]
        static void SpinOnce(Stage stage)
        {
            Stand(stage);
            stage.Play(Spin(20.3f, 90.7f));
        }

        [GoesBack(typeof(SpinClip), typeof(Pose), typeof(LocalTransform))]
        static void SpinTwice(Stage stage)
        {
            Stand(stage);
            stage.Play(Spin(20.3f, 90.7f), 0, 5).Play(Spin(0f, -90f), 5, 1).Play(Spin(0f, 13f), 9, 4);
        }

        [GoesBack(typeof(TintClip), typeof(Tint))]
        static void TintOnce(Stage stage) => stage.Play(Tint(0.3f, 0.7f));

#if TL_URP
        [GoesBack(typeof(TintClip), typeof(Tint), typeof(URPMaterialPropertyBaseColor))]
        static void TintTheShownColors(Stage stage)
        {
            stage.Entities.AddComponentData(stage.Player, new URPMaterialPropertyBaseColor { Value = new float4(0.1f, 0.2f, 0.3f, 0.4f) });
            var sword = stage.Spawn("Sword", typeof(URPMaterialPropertyBaseColor));
            stage.Entities.SetComponentData(sword, new URPMaterialPropertyBaseColor { Value = new float4(0.5f, 0.6f, 0.7f, 0.8f) });
            stage.Entities.AddBuffer<TintedChildRenderer>(stage.Player).Add(new TintedChildRenderer { Renderer = sword });
            stage.Keep(buffer => buffer.Keep<URPMaterialPropertyBaseColor>()).Play(Tint(0.3f, 0.7f), 3, 5).Play(Tint(0.9f, 0.1f), 7, 5);
        }
#endif

        [GoesBack(typeof(MoveClip), typeof(Pose), typeof(Tint), typeof(LocalTransform))]
        static void EveryMotionAtOnce(Stage stage)
        {
            Stand(stage);
            stage.Play(Move(4.1f, 6.3f), 4, 4).Play(Step(0.7f), 2, 11).Play(Scale(2.1f, 3.3f), 3, 5).Play(Spin(20.3f, 90.7f), 5, 6).Play(Tint(0.3f, 0.7f), 1, 7).Play(Scale(0.1f, 0.7f), 6, 6);
        }
    }
}
