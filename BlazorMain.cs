using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

// Linked (not copied) into all three projects. There is deliberately nothing here but a "did the
// runtime start" probe — no threading APIs are used. The failure happens during runtime
// initialization, before any of this runs.

var host = WebAssemblyHostBuilder.CreateDefault(args).Build();

var framework = RuntimeInformation.FrameworkDescription;
var processors = Environment.ProcessorCount;

Console.WriteLine($"[repro] managed Main reached on {framework}");

var js = host.Services.GetService(typeof(IJSRuntime)) as IJSRuntime;
if (js is not null)
{
    await js.InvokeVoidAsync(
        "reproStatus",
        $"OK — runtime started and managed Main ran.\n\n{framework}\nProcessorCount: {processors}",
        true);
}

await host.RunAsync();
