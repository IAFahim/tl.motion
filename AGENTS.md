# Repository rules

## Start here

- Before any work, pull the skill repo (`git -C <clone of https://github.com/IAFahim/unity-cli-skill> pull --ff-only`, clone it if missing) and read `skills/unity-cli-field-notes/SKILL.md`. Its owner rules apply here.
- Never hand-write or hand-edit Unity-serialized files (`.meta` included). Let Unity create them.
- No code comments.

## What this is

The Motion pack of [tl](https://github.com/IAFahim/tl): `com.tl.pack.motion`, assembly `Tl.Pack.Motion`. One C# file, `Tl.Pack.Motion/Motion.cs`, holds the clips, tracks and kinds and is the same on plain .NET and in Unity. The other folders are the Unity half: one folder per assembly, named after it, plus `Samples~/MotionDemo`. They use internals of `com.tl.unity`, which grants them by assembly name, so do not rename an assembly. The .NET project is tl's `packs/Motion.DotNet`. Add no `.csproj` here: Unity's build reads project files inside a package.

Saved timelines store the assembly name, the namespace and the clip struct names, and scenes store the `.meta` GUIDs. Do not change them.

## Changing it

tl pins this repository as the submodule `packs/Motion`. Change it here, push, then move the pin in tl:

```sh
git -C packs/Motion pull origin main
git add packs/Motion
```

tl and this repository move together: a change that moves code between them must land with tl's pin in one tl pull request. tl's gates test it: `dotnet test tests/Tl.Packs.Tests -c Release`, and `TL_UNITY_PACKS=1 bash eng/unity/test-com-tl-unity.sh`.
