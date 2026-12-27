# tl.motion

Move, Step, Scale, Spin and Tint clips for [tl](https://github.com/IAFahim/tl) timelines. It is the package `com.tl.pack.motion`, the same C# on plain .NET and in Unity.

| Clips | Write |
|---|---|
| Move, Step, Scale, Spin | `Pose` (position, scale, yaw) |
| Tint | `Tint` |

When two Move clips play at once, the one with the higher `Priority` wins. Step clips add up.

## In Unity

Install the host first, then this package, with Package Manager > **+** > **Install package from git URL**. Both must be current: an older `com.tl.unity` still carries Motion's Unity code, and Unity then reports duplicate assemblies.

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
https://github.com/IAFahim/tl.motion.git#main
```

The package compiles only while `com.tl.unity` is installed. It shows `Pose` and `Tint` on a GameObject or an entity, and has the **Motion demo** sample (**Package Manager** > **Tl Motion Pack** > **Samples**).

## Layout

| Folder | Holds |
|---|---|
| `Tl.Pack.Motion` | Clips, tracks and kinds. No Unity code is needed to use them. |
| `Tl.Unity.Pack.Motion` | The ECS systems that put `Pose` and `Tint` on entities. |
| `Tl.Unity.Pack.Motion.GameObject` | `TlMove`, `TlStep`, `TlScale`, `TlSpin` and `TlTint` for plain GameObjects. |
| `Tl.Unity.Pack.Motion.Editor` | Baking and Edit mode tint preview. |
| `Tl.Pack.Motion.Tests`, `Tl.Unity.Pack.Motion.GameObject.Tests` | Unity tests. |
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
