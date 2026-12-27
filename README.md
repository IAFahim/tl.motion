# tl.motion

Move, Step, Scale, Spin and Tint clips for [tl](https://github.com/IAFahim/tl) timelines. It is the package `com.tl.pack.motion`, the same C# on plain .NET and in Unity.

| Clips | Write |
|---|---|
| Move, Step, Scale, Spin | `Pose` (position, scale, yaw) |
| Tint | `Tint` |

When two Move clips play at once, the one with the higher `Priority` wins. Step clips add up.

## In Unity

Install the host first, then this package, with Package Manager > **+** > **Install package from git URL**:

```
https://github.com/IAFahim/tl.git?path=/unity/com.tl.unity#main
https://github.com/IAFahim/tl.motion.git#main
```

The package compiles only while `com.tl.unity` is installed. The host also holds what shows `Pose` and `Tint` on a GameObject or an entity ([Packs/Motion](https://github.com/IAFahim/tl/tree/main/unity/com.tl.unity/Packs/Motion)) and the **Motion demo** sample.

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

The tests in `Tests` run in Unity; add `com.tl.pack.motion` to `testables` in the project's manifest. The .NET tests are in [tl/tests/Tl.Packs.Tests](https://github.com/IAFahim/tl/tree/main/tests/Tl.Packs.Tests).
