//+:cnd:noEmit
#pragma warning disable UNOASPIRE001 // The Uno.Extensions.Aspire.Hosting API is experimental.
var builder = DistributedApplication.CreateBuilder(args);

#if (useAspireServer)
var api = builder.AddDotnetProject("api", "../MyExtensionsApp.1.Server/MyExtensionsApp.1.Server.csproj");

#endif
// See https://platform.uno/docs/articles/external/uno.extensions/doc/Learn/Aspire/HowTo-Aspire.html
var app = builder.AddUnoProject("app", "../MyExtensionsApp.1/MyExtensionsApp.1.csproj");
#if (useDesktop)

#if (useAspireServer)
app.AddDesktop()
    .WithReference(api)
    .WaitFor(api);
#else
app.AddDesktop();
#endif
#endif
#if (useWasm)

// Start the WebAssembly head from the dashboard.
#if (useAspireServer)
var wasm = app.AddWebAssembly()
    .WithReference(api)
    .WaitFor(api);

// The browser calls the API from the WebAssembly head's origin.
api.WithEnvironment("Cors__Origin", wasm.GetEndpoint("http"));
#else
app.AddWebAssembly();
#endif
#endif
#if (useAndroid)

// Start the Android head from the dashboard: it asks for an emulator.
#if (useAspireServer)
app.AddAndroidEmulator()
    .WithReference(api)
    .WaitFor(api);
#else
app.AddAndroidEmulator();
#endif
#endif
#if (useIOS)

// Start the iOS head from the dashboard: it asks for a simulator. It needs a Mac with Xcode.
if (OperatingSystem.IsMacOS())
{
#if (useAspireServer)
    // The simulator calls the API over http, so the Server does not redirect it to https. Not when publishing.
    if (builder.ExecutionContext.IsRunMode)
    {
        api.WithEnvironment("HttpsRedirection__Enabled", "false");
    }

    app.AddiOSSimulator()
        .WithReference(api)
        .WaitFor(api);
#else
    app.AddiOSSimulator();
#endif
}
#endif

builder.Build().Run();
