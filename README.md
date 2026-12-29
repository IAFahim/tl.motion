# tl.motion

Move, Step, Scale, Spin and Tint clips for [tl](https://github.com/IAFahim/tl) timelines. It is the package `com.tl.pack.motion`, the same C# on plain .NET and in Unity.

| Clips | Write |
|---|---|
| Move, Step, Scale, Spin | `Pose` (position, scale, yaw) |
| Tint | `Tint` |

When two Move clips play at once, the one with the higher `Priority` wins. Step clips add up.

## Reaching the last sample

Move, Spin, Scale and Tint write **To** exactly on the last tick, including on a one-tick clip. A linear 60-tick Move from 0 to 6 lands at 6 on tick 59. An 18-tick Spin from 0 to 90 lands at 90 on tick 17.

Existing timelines use this rule as soon as you upgrade. Earlier ticks sample the stored **Ease** curve at `tick / (length - 1)`. A curve ending away from 1 can jump to **To** on its final tick. To keep a falling 1-to-0 motion smooth, swap **From** and **To** and use a rising 0-to-1 curve. Recompute saved pose hashes and replay comparisons after upgrading all peers together. The timeline files and curve keys need no conversion. Step still accumulates its per-tick delta.

## Going back

N steps back undo exactly the last N steps, see [Backward play](https://github.com/IAFahim/tl/blob/main/docs/rewind.md#backward-play). Playing a tick backward shows the tick before it, so Move, Spin, Scale and Tint land on the value they had there.

In Unity the first tick of a clip goes back too: the object gets the position, turn, size and color it had before the clip, on entities and on GameObjects. Entities remember this by themselves:

- At most the last 512 changes of clips per object, 64 bytes each, and the last 800 ticks of a Step, 20 bytes each. When a list is full, its oldest quarter goes, so a Step goes back at least 10 seconds at 60 ticks a second. What is older doesn't come back exactly.
- A timeline that starts out backward has nothing to go back to.
- A feeder of your own for one of the kinds that set a value (`MotionPosition`, `MotionScale`, `MotionYaw`, `MotionTint`) has to answer for the tick before when `frame.IsBackward` is true, as the clips here do.

Plain .NET has no such memory. There, after going back past the start of a clip, `Pose` and `Tint` keep the clip's **From**, so a .NET server and a Unity client differ from then on. Use the [rewind buffer](https://github.com/IAFahim/tl/blob/main/docs/rewind.md) when both must agree.

## In Unity

Install the host first, then this package, with Package Manager > **+** > **Install package from git URL**. Both must be current: an older `com.tl.unity` still carries Motion's Unity code, and Unity then reports duplicate assemblies.

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
https://github.com/IAFahim/tl.motion.git#main
```

The package compiles only while `com.tl.unity` is installed. It shows `Pose` and `Tint` on a GameObject or an entity, and has the **Motion demo** sample (**Package Manager** > **Tl Motion Pack** > **Samples**).

### On a GameObject

1. Add a track from the **Motion** entries of the Timeline track menu and drag the object into the track header.
2. Select the Playable Director and click **Add TlStep** (or **TlMove**, **TlSpin**, **TlScale**, **TlTint**). The components are also under **Add Component > Tl > Motion**.

| Clip | On the GameObject |
|---|---|
| Step | Starts from the object's own local position and adds **By**. On a loop it carries on from where the last pass ended, and movement by your own code is kept |
| Move | Writes the local position from **From** to **To**. The highest **Priority** wins when two tracks reach one object |
| Spin | Turns on top of the resting rotation |
| Scale | Stretches on top of a uniform scale and replaces a non-uniform one |
| Tint | Sets `_BaseColor` on the object's renderers through a property block. A child with its own **TlTint** keeps its color |

Put clips that should act at the same time on separate tracks: on one track the first clip wins an overlap, as it does on an entity. Across tracks Steps add up, also on top of a Move.

In Play mode the object stays where the timeline brought it when playback stops or the component is disabled. Rewinding, or editing a clip while it plays, puts it back at the start of the current pass and replays. Outside Play mode, leaving the preview restores the original values.

## Layout

| Folder | Holds |
|---|---|
| `Tl.Pack.Motion` | Clips, tracks and kinds. No Unity code is needed to use them. |
| `Tl.Unity.Pack.Motion` | The ECS systems that put `Pose` and `Tint` on entities. |
| `Tl.Unity.Pack.Motion.GameObject` | `TlMove`, `TlStep`, `TlScale`, `TlSpin` and `TlTint` for plain GameObjects. |
| `Tl.Unity.Pack.Motion.Editor` | Baking and Edit mode tint preview. |
| `Tl.Pack.Motion.Tests`, `Tl.Unity.Pack.Motion.Tests`, `Tl.Unity.Pack.Motion.GameObject.Tests` | Unity tests. |
| `Tl.Unity.Pack.Motion.GoesBack.Tests` | Plays every clip and random games forward and back, and compares each tick. |
| `Samples~/MotionDemo` | The demo, with its own tests. |

Each folder is one assembly with the same name. The demo folder has three.

## In .NET

This repository holds the source. Its .NET project is in tl, at `packs/Motion.DotNet`, and compiles it from the submodule `packs/Motion`:

```sh
git clone --recurse-submodules https://github.com/IAFahim/tl.git
dotnet build tl/packs/Motion.DotNet -c Release
```

```xml
<ProjectReference Include="../tl/packs/Motion.DotNet/Tl.Pack.Motion.csproj" />
```

## Tests

The `Tests` folders run in Unity; add `com.tl.pack.motion` to `testables` in the project's manifest. The .NET tests are in [tl/tests/Tl.Packs.Tests](https://github.com/IAFahim/tl/tree/main/tests/Tl.Packs.Tests).
