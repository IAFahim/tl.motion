using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Tl;
using Tl.Gen.Tlb;
using Tl.Pack.Motion;
using Tl.Unity;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Core;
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
    public sealed class MotionGamesGoBack
    {
        const float Tick = 1f / 60f;

        TlLibrary library;
        World world;
        EntityManager manager;
        FixedStepSimulationSystemGroup step;

        static unsafe byte[] Raw<T>(T value) where T : unmanaged
        {
            var bytes = new byte[sizeof(T)];
            fixed (byte* at = bytes) *(T*)at = value;
            return bytes;
        }

        static TypedTrack Track<T>(uint start, uint end, T clip) where T : unmanaged
            => new TypedTrack { Type = typeof(TlNoSettings<T>), Clips = { new TypedClip { Type = typeof(T), Start = start, End = end, Data = Raw(clip) } } };

        void Play(params TypedTimeline[] timelines)
        {
            var manifest = LibraryBake.Manifest(timelines.Select(x => x.Name).ToList(), new List<string>(), 60);
            var kinds = LibraryBake.Kinds(new[] { typeof(MotionPositionKind).Assembly });
            var parts = new List<LibraryPart>();
            foreach (var timeline in timelines)
            {
                var tlb = LibraryBake.BakeTyped(timeline, manifest);
                parts.Add(new LibraryPart { Name = timeline.Name, Tlb = tlb, Kinds = LibraryBake.KindPayload(timeline.Name, tlb, kinds) });
            }
            library = TlLibrary.FromBytes(LibraryAssembler.Assemble(parts, 60, LibrarySettings.Default));
            world = new World("Motion goes back");
            manager = world.EntityManager;
            library.Publish(manager);
            DefaultWorldInitialization.AddSystemsToRootLevelSystemGroups(world, DefaultWorldInitialization.GetAllSystems(WorldSystemFilterFlags.Default).Where(IsNeeded).ToArray());
            step = world.GetExistingSystemManaged<FixedStepSimulationSystemGroup>();
            step.RateManager = null;
        }

        static bool IsNeeded(Type system)
        {
            var name = system.IsGenericType ? system.GenericTypeArguments[0].Assembly.GetName().Name : system.Assembly.GetName().Name;
            return name == "Tl.Unity" || name == "Tl.Pack.Motion" || name == "Tl.Unity.Pack.Motion" || system.Name.Contains("FixedStep") || system == typeof(BeginSimulationEntityCommandBufferSystem);
        }

        [TearDown]
        public void Drop()
        {
            world?.Dispose();
            library?.Dispose();
            world = null;
            library = null;
        }

        void Run()
        {
            world.SetTime(new TimeData(world.Time.ElapsedTime + Tick, Tick));
            step.Update();
            manager.CompleteAllTrackedJobs();
        }

        void Ask(Entity actor, TimelineRequest request) => manager.GetBuffer<TimelineRequest>(actor).Add(request);

        unsafe void Look<T>(Entity actor, StringBuilder into) where T : unmanaged, IComponentData
        {
            if (!manager.HasComponent<T>(actor)) return;
            var value = manager.GetComponentData<T>(actor);
            into.Append(' ').Append(typeof(T).Name).Append(' ');
            for (var i = 0; i < sizeof(T); i += 4) into.Append((i == 0 ? "" : ",") + ((float*)&value)[i / 4].ToString("R"));
        }

        string Look(List<Entity> actors)
        {
            var into = new StringBuilder();
            foreach (var actor in actors)
            {
                into.Append(actors.IndexOf(actor)).Append(':');
                if (manager.HasComponent<Pose>(actor))
                {
                    var pose = manager.GetComponentData<Pose>(actor);
                    into.Append($" pose {pose.Has} {Exact(pose.Position)} {Exact(pose.Scale)} {pose.Yaw:R}");
                }
                if (manager.HasComponent<Tint>(actor))
                {
                    var tint = manager.GetComponentData<Tint>(actor);
                    into.Append($" tint {tint.Has} {tint.Color.R:R} {tint.Color.G:R} {tint.Color.B:R} {tint.Color.A:R}");
                }
                Look<LocalTransform>(actor, into);
                Look<PostTransformMatrix>(actor, into);
#if TL_URP
                Look<URPMaterialPropertyBaseColor>(actor, into);
#endif
                into.Append('\n');
            }
            return into.ToString();
        }

        static string Exact(Place value) => $"{value.x:R} {value.y:R} {value.z:R}";

        TypedTimeline Story(string name, System.Random random)
        {
            float Some() => (float)random.NextDouble() * 7f - 3f;
            Place Any() => new Place(Some(), Some(), Some());
            TlCurve Bend()
            {
                var curve = default(TlCurve);
                for (var i = 0; i < TlCurve.Samples; i++) curve[i] = Some();
                return curve;
            }
            var story = new TypedTimeline { Name = name, Loops = random.Next(2) == 0 };
            story.Duration = story.Loops ? (uint)random.Next(31, 40) : 400;
            for (var i = random.Next(1, 9); i > 0; i--)
            {
                var start = (uint)random.Next(0, 20);
                var end = start + (uint)random.Next(1, 12);
                story.Tracks.Add(random.Next(5) switch
                {
                    0 => Track(start, end, new MoveClip { From = Any(), To = Any(), Ease = Bend(), Priority = random.Next(3) }),
                    1 => Track(start, end, new StepClip { By = Any(), Ease = Bend() }),
                    2 => Track(start, end, new ScaleClip { From = Any(), To = Any(), Ease = Bend() }),
                    3 => Track(start, end, new SpinClip { FromYaw = Some() * 40f, ToYaw = Some() * 40f, Ease = Bend() }),
                    _ => Track(start, end, new TintClip { From = new Rgba(Some(), Some(), Some(), 1f), To = new Rgba(Some(), Some(), Some(), Some()), Ease = Bend() })
                });
            }
            return story;
        }

        Entity Actor(System.Random random)
        {
            var actor = manager.CreateEntity(typeof(LocalTransform), typeof(Tl.Unity.Playback), typeof(TimelineRequest), typeof(TimelinePlaying));
            manager.SetComponentEnabled<TimelinePlaying>(actor, false);
            manager.SetComponentData(actor, LocalTransform.FromPositionRotation(new float3(random.Next(10), 0.1f, 0.7f), quaternion.Euler(0.3f, random.Next(3), 0.1f)));
            if (random.Next(2) == 0) manager.AddComponentData(actor, new PostTransformMatrix { Value = float4x4.Scale(1.1f, 0.7f, 0.3f) });
#if TL_URP
            if (random.Next(2) == 0) manager.AddComponentData(actor, new URPMaterialPropertyBaseColor { Value = new float4(0.1f, 0.2f, 0.3f, 0.4f) });
#endif
            return actor;
        }

        [Test]
        public void ActorsWithManyTimelinesGoBackExactly([Range(1, 60)] int seed)
        {
            var random = new System.Random(seed);
            Play(Story("a", random), Story("b", random), Story("c", random));
            var actors = new List<Entity>();
            for (var i = 0; i < 6; i++)
            {
                var actor = Actor(random);
                actors.Add(actor);
                for (ushort timeline = 1; timeline < 4; timeline++)
                {
                    if (timeline != 1 + i % 3 && random.Next(2) == 0) continue;
                    Ask(actor, TimelineRequest.Start((byte)timeline, timeline, 0));
                    if (random.Next(3) == 0) manager.GetBuffer<TimelineRequest>(actor).SetSpeed(timeline, (ushort)random.Next(5, 50));
                }
            }
            var seen = new List<string>();
            for (var i = 0; i < 90; i++)
            {
                Run();
                seen.Add(Look(actors));
            }
            using var way = manager.CreateEntityQuery(typeof(TimelineStep));
            foreach (var turn in new[] { 40, 0 })
            {
                way.SetSingleton(new TimelineStep { Forward = false });
                for (var i = 88; i >= turn; i--)
                {
                    Run();
                    Assert.AreEqual(seen[i], Look(actors), "back to " + i);
                }
                way.SetSingleton(new TimelineStep { Forward = true });
                for (var i = turn + 1; i < 90; i++)
                {
                    Run();
                    Assert.AreEqual(seen[i], Look(actors), "forward to " + i);
                }
            }
        }
    }
}
