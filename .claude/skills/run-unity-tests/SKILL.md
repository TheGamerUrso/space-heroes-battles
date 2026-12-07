---
name: run-unity-tests
description: Run BLASTER 2's EditMode tests (or a compile check) with the Unity CLI, and add a test for new logic. Use after any C# change, or when asked to test, verify or compile.
---

# Run the Unity tests

Tests live in `Assets/Editor/Tests/` (namespace `TheGamerUrso.Tests`, compiled into `Assembly-CSharp-Editor`, so they can use any game class).

## Where they can run

- **Cloud session (no Unity):** you cannot compile or run tests. Write the test, push the branch, and say plainly "not compiled or tested". If a Remote Control session on Petros's PC is available, run the tests there instead.
- **Petros's PC (Windows):** Unity CLI and Unity 6000.6.x are installed. `unity test` needs the project closed in the Editor. Check first (`Temp/UnityLockfile`, or a `Unity.exe` window titled `space-heroes-battles`). If it is open, ask Petros to save and close it. Never kill it.

## Commands

```bash
unity --version                                   # CLI present?
unity test <project> --mode EditMode --output <outside-repo>/editmode.xml --timeout 1800
unity test <project> --mode EditMode --filter "TheGamerUrso.Tests.EventBusTests" --output <outside-repo>/filter.xml
```

Exit codes: `0` all passed, `8` tests failed (read the XML report, fix the code, re-run only the failures with `--filter`), `6` no verdict (compile error, licence or crash: read the log), `14` timeout. Keep reports outside the repo (e.g. `%TEMP%\blaster-tests\`). Never re-run a suite on unchanged code.

With the Editor open and the Pipeline package installed (`com.unity.pipeline`, already in the manifest): `unity status`, `unity recompile`, `unity command console status` give a compile check without closing it.

## Writing a test

- One file per class under test: `Assets/Editor/Tests/<ClassName>Tests.cs`, `namespace TheGamerUrso.Tests`.
- Test pure logic: services, `EventBus`, helpers, data classes, ScriptableObject methods. Don't load scenes in EditMode tests.
- ScriptableObjects: `ScriptableObject.CreateInstance<T>()` in `[SetUp]`, `Object.DestroyImmediate` in `[TearDown]`.
- `GameContext` is static and shared: declare a private interface per test and unregister in `finally`.
- Expected warnings and errors: `LogAssert.Expect(LogType.Warning, new Regex("..."))`. An unexpected `Debug.LogError` fails the test.
- Unity creates the `.meta` for a new test file on import. Commit it from the machine that ran Unity, and never write one by hand.
- Follow the style in `GameContextTests.cs`: `//====` separators between tests, and names like `Method_Condition_Result`.
