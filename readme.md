# Blazor WebAssembly with `WasmEnableThreads=true` fails to start on .NET 11

A Blazor WebAssembly app built with `<WasmEnableThreads>true</WasmEnableThreads>` does not start on
.NET 11. The mono runtime hits an assertion during initialization, before any managed code runs. The
identical app on .NET 10 starts normally.

| | Target framework | `WasmEnableThreads` | Result |
|---|---|---|---|
| `Net10Threads/` | net10.0 | **true** | starts — `ProcessorCount: 16` |
| `Net11Threads/` | net11.0 | **true** | **runtime never starts** |
| `Net11NoThreads/` | net11.0 | false | starts — `ProcessorCount: 1` |

This is a regression: threaded wasm works on .NET 10 and does not on .NET 11.

The two controls isolate it to that one property on that one runtime. `Net11NoThreads` differs from
`Net11Threads` **only** by `WasmEnableThreads`, so the app itself is fine. `Net10Threads` keeps the
property and changes only the runtime. `BlazorMain.cs` is *linked* into all three, so the managed
code is byte-identical — and it uses no threading APIs at all, it only reports that it ran.

`crossOriginIsolated` is `true` on both threaded pages, so this is not a COOP/COEP headers problem.

## Running it

```bash
dotnet run --project Net11Threads/Net11Threads.csproj
```

```bash
dotnet run --project Net11NoThreads/Net11NoThreads.csproj
```

```bash
dotnet run --project Net10Threads/Net10Threads.csproj
```

Open `http://localhost:5120`, `:5121`, `:5122`. The working pages report `OK — runtime started and
managed Main ran`; the failing one stays on `loading...`.

Each page keeps the first 200 console lines in `window.reproLog`. In the browser console:

```js
copy(reproLog.join('\n'))
```

## Observed output

`Net11Threads`, in the browser console (paths shortened):

```
[MONO] * Assertion at /__w/1/s/src/runtime/src/mono/mono/utils/mono-threads-wasm.c:201, condition `<disabled>' not met

Error
    at Xc (/_framework/dotnet.runtime.js:3:190312)
    at dotnet.native.wasm.wasm_trace_logger
    at dotnet.native.wasm.eglib_log_adapter
    at dotnet.native.wasm.monoeg_g_logv_nofree
    at dotnet.native.wasm.monoeg_assertion_message
    at dotnet.native.wasm.mono_assertion_message
    at dotnet.native.wasm.mono_assertion_message_disabled
    at dotnet.native.wasm.mono_threads_platform_get_stack_bounds
    at dotnet.native.wasm.mono_thread_info_get_stack_bounds
    at dotnet.native.wasm.mono_thread_info_attach

program exited (with status: 1), but keepRuntimeAlive() is set (counter=1) due to an async operation,
so halting execution but not exiting the runtime or preventing further async execution

MONO_WASM: onRuntimeInitializedAsync() failed [object Object]
```

The failure is in `mono_threads_platform_get_stack_bounds`, reached from `mono_thread_info_attach`
while attaching the first thread. No managed code executes — `[repro] managed Main reached` never
prints, and the status block never leaves `loading...`.

## Why this matters beyond the feature itself

`WasmEnableThreads=true` is the documented way to allow blocking synchronization primitives on
browser-wasm. .NET 11 made `SemaphoreSlim.Wait` throw `PlatformNotSupportedException` on
single-threaded wasm, which breaks libraries that take uncontended blocking waits — Roslyn's
workspace APIs among them
([repro](https://github.com/SimonCropp/roslyn-wasm-blocking-wait)).

So on .NET 11 both paths are currently closed: the single-threaded build rejects the blocking wait,
and the threaded build that would permit it does not start.

## Environment

| | |
|---|---|
| SDK | 11.0.100-preview.6.26359.118 (pinned in `global.json`) |
| Runtimes | .NET 11.0.0-preview.6.26359.118 and .NET 10.0.9 |
| Workload | `wasm-tools` |
| OS | Windows 11 |
| Browser | Chromium 148 |

All three projects build with the .NET 11 SDK; `Net10Threads` targets net10.0 and runs on the .NET 10
runtime. Only .NET 11 preview 6 was tested — it is the latest published preview at time of writing.
