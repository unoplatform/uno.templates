# Uno.Sdk

The Uno.Sdk powers the Uno Platform Single Project, including the ability to implicitly and easily manage many commonly used NuGet Packages with your Uno Platform application. Below is a table of the MSBuild Properties which you can use to override the default versions provided by this version of the SDK. You will also find the full Package manifest to give you a better idea of the packages' versions, or to better understand which variable to use for the packages that you want to override.

<!-- The table below is generated from the "versionProperty" of each group in packages.json, or kept as
     written when no group has one. Other tools parse its rows, so keep their format: two cells, the
     property name (optionally followed by * or ** for a footnote) then its version, UnoVersion* first. -->
<!-- VersionProperties:Start -->

| MSBuild Property | Default Version |
|----------------|:---------------:|
| UnoVersion* | 7.2.0-dev.68 |
| UnoExtensionsVersion | 8.1.0-dev.129 |
| UnoToolkitVersion | 11.1.0-dev.31 |
| UnoThemesVersion | 9.1.0-dev.67 |
| UnoCSharpMarkupVersion | 7.1.0-dev.5 |
| UnoReactorVersion | 0.2.0-dev.8 |
| UnoHotTestingVersion | 0.1.0-dev.225 |
| UnoWasmBootstrapVersion** | 10.1.1 |
| UnoLoggingVersion | 1.7.0 |
| UnoCoreLoggingSingletonVersion | 5.0.0 |
| UnoDspTasksVersion | 1.4.0 |
| UnoResizetizerVersion | 2.1.0-dev.5 |
| SkiaSharpVersion | 4.158.1 |
| SvgSkiaVersion | 5.2.3 |
| WinAppSdkVersion | 2.5.1 |
| WinAppSdkBuildToolsVersion | 10.0.28000.3231 |
| WinAppSdkBuildToolsWinAppVersion | 0.8.0 |
| MicrosoftLoggingVersion** | 10.0.16 |
| MicrosoftIdentityClientVersion | 4.93.0 |
| CommunityToolkitMvvmVersion | 8.4.2 |
| PrismVersion | 9.0.537 |
| AndroidMaterialVersion | 1.14.0.6 |
| AndroidXSplashScreenVersion | 1.2.0.3 |
| AndroidXAppCompatVersion | 1.8.0 |
| AndroidXRecyclerViewVersion | 1.4.0.6 |
| AndroidXActivityVersion | 1.13.0.1 |
| AndroidXBrowserVersion | 1.10.0.1 |
| AndroidXSwipeRefreshLayoutVersion | 1.2.0.3 |
| AndroidXLeanbackVersion | 1.2.0.4 |
| AndroidXCarAppVersion | 1.7.0.4 |
| AndroidXWearVersion | 1.4.0.2 |
| AndroidXWearTilesVersion | 1.6.2 |
| AndroidXNavigationVersion | 2.9.8.1 |
| AndroidXCollectionVersion | 1.6.0.1 |
| AndroidXFragmentVersion | 1.9.0 |
| AndroidXLifecycleVersion | 2.11.0.1 |
| MauiVersion** | 10.0.130 |

<!-- VersionProperties:End -->

\* UnoVersion cannot be changed via MSBuild. You must change the SDK Version to change the UnoVersion.
\*\* This version may have a different version for .NET 11.0.

```json
[
  {
    "group": "Core",
    "version": "7.2.0-dev.68",
    "packages": [
      "Uno.WinUI",
      "Uno.WinUI.Composition.Skia",
      "Uno.WinUI.Composition.WebGpu",
      "Uno.UI.Adapter.Microsoft.Extensions.Logging",
      "Uno.WinUI.GooglePlay",
      "Uno.WinUI.Foldable",
      "Uno.WinUI.MSAL",
      "Uno.WinUI.Svg",
      "Uno.WinUI.DevServer",
      "Uno.WinUI.Runtime.Linux.FrameBuffer",
      "Uno.WinUI.Runtime.MacOS",
      "Uno.WinUI.Runtime.Win32",
      "Uno.WinUI.Runtime.Wayland",
      "Uno.WinUI.Runtime.X11",
      "Uno.WinUI.Runtime.Android",
      "Uno.WinUI.Runtime.AppleUIKit",
      "Uno.WinUI.Runtime.WebAssembly.Browser",
      "Uno.WinUI.MediaPlayer.X11",
      "Uno.WinUI.MediaPlayer.Win32",
      "Uno.WinUI.WebView.X11",
      "Uno.WinUI.Graphics3DGL",
      "Uno.WinUI.Graphics2DSK",
      "Uno.WinUI.Graphics3DWebGpu",
      "Uno.WinUI.SpellChecking"
    ]
  },
  {
    "group": "WasmBootstrap",
    "version": "10.1.1",
    "packages": [
      "Uno.Wasm.Bootstrap",
      "Uno.Wasm.Bootstrap.DevServer",
      "Uno.Wasm.Bootstrap.Server"
    ],
    "versionOverride": {
      "net10.0": "10.1.1",
      "net11.0": "11.1.0-dev.9"
    }
  },
  {
    "group": "OSLogging",
    "version": "1.7.0",
    "packages": [
      "Uno.Extensions.Logging.OSLog",
      "Uno.Extensions.Logging.WebAssembly.Console"
    ]
  },
  {
    "group": "CoreLogging",
    "version": "5.0.0",
    "packages": [
      "Uno.Core.Extensions.Logging.Singleton"
    ]
  },
  {
    "group": "Dsp",
    "version": "1.4.0",
    "packages": [
      "Uno.Dsp.Tasks"
    ]
  },
  {
    "group": "Resizetizer",
    "version": "2.1.0-dev.5",
    "packages": [
      "Uno.Resizetizer"
    ]
  },
  {
    "group": "sdkextras",
    "version": "6.5.0-dev.8",
    "packages": [
      "Uno.Sdk.Extras"
    ]
  },
  {
    "group": "settings",
    "version": "2.1.0-dev.31",
    "packages": [
      "Uno.Settings.DevServer"
    ]
  },
  {
    "group": "hotdesign",
    "version": "2.2.0-dev.179",
    "packages": [
      "Uno.UI.HotDesign"
    ]
  },
  {
    "group": "SkiaSharp",
    "version": "4.158.1",
    "packages": [
      "SkiaSharp.Skottie",
      "SkiaSharp.Views.WinUI",
      "SkiaSharp.NativeAssets.Android",
      "SkiaSharp.NativeAssets.iOS",
      "SkiaSharp.NativeAssets.tvOS",
      "SkiaSharp.NativeAssets.Linux",
      "SkiaSharp.NativeAssets.macOS",
      "SkiaSharp.NativeAssets.Win32",
      "SkiaSharp.NativeAssets.WebAssembly"
    ]
  },
  {
    "group": "SvgSkia",
    "version": "5.2.3",
    "packages": [
      "Svg.Skia"
    ]
  },
  {
    "group": "WinAppSdk",
    "version": "2.5.1",
    "packages": [
      "Microsoft.WindowsAppSDK"
    ]
  },
  {
    "group": "WinAppSdkBuildTools",
    "version": "10.0.28000.3231",
    "packages": [
      "Microsoft.Windows.SDK.BuildTools"
    ]
  },
  {
    "group": "WinAppSdkBuildToolsWinApp",
    "version": "0.8.0",
    "packages": [
      "Microsoft.Windows.SDK.BuildTools.WinApp"
    ]
  },
  {
    "group": "MicrosoftLoggingConsole",
    "version": "10.0.16",
    "packages": [
      "Microsoft.Extensions.Logging.Console"
    ],
    "versionOverride": {
      "net10.0": "10.0.16",
      "net11.0": "11.0.1"
    }
  },
  {
    "group": "MsalClient",
    "version": "4.93.0",
    "packages": [
      "Microsoft.Identity.Client",
      "Microsoft.Identity.Client.Extensions.Msal"
    ]
  },
  {
    "group": "Mvvm",
    "version": "8.4.2",
    "packages": [
      "CommunityToolkit.Mvvm"
    ]
  },
  {
    "group": "Prism",
    "version": "9.0.537",
    "packages": [
      "Prism.DryIoc.Uno.WinUI",
      "Prism.Uno.WinUI",
      "Prism.Uno.WinUI.Markup"
    ]
  },
  {
    "group": "UnoFonts",
    "version": "2.11.0-dev.5",
    "packages": [
      "Uno.Fonts.OpenSans",
      "Uno.Fonts.Fluent",
      "Uno.Fonts.Roboto"
    ]
  },
  {
    "group": "AndroidMaterial",
    "version": "1.14.0.6",
    "packages": [
      "Xamarin.Google.Android.Material"
    ]
  },
  {
    "group": "AndroidXSplashScreen",
    "version": "1.2.0.3",
    "packages": [
      "Xamarin.AndroidX.Core.SplashScreen"
    ]
  },
  {
    "group": "AndroidXAppCompat",
    "version": "1.8.0",
    "packages": [
      "Xamarin.AndroidX.AppCompat"
    ]
  },
  {
    "group": "AndroidXRecyclerView",
    "version": "1.4.0.6",
    "packages": [
      "Xamarin.AndroidX.RecyclerView"
    ]
  },
  {
    "group": "AndroidXActivity",
    "version": "1.13.0.1",
    "packages": [
      "Xamarin.AndroidX.Activity"
    ]
  },
  {
    "group": "AndroidXBrowser",
    "version": "1.10.0.1",
    "packages": [
      "Xamarin.AndroidX.Browser"
    ]
  },
  {
    "group": "AndroidXSwipeRefreshLayout",
    "version": "1.2.0.3",
    "packages": [
      "Xamarin.AndroidX.SwipeRefreshLayout"
    ]
  },
  {
    "group": "AndroidXLeanback",
    "version": "1.2.0.4",
    "packages": [
      "Xamarin.AndroidX.Leanback"
    ]
  },
  {
    "group": "AndroidXCarApp",
    "version": "1.7.0.4",
    "packages": [
      "Xamarin.AndroidX.Car.App.App"
    ]
  },
  {
    "group": "AndroidXWear",
    "version": "1.4.0.2",
    "packages": [
      "Xamarin.AndroidX.Wear"
    ]
  },
  {
    "group": "AndroidXWearTiles",
    "version": "1.6.2",
    "packages": [
      "Xamarin.AndroidX.Wear.Tiles"
    ]
  },
  {
    "group": "AndroidXNavigation",
    "version": "2.9.8.1",
    "packages": [
      "Xamarin.AndroidX.Navigation.UI",
      "Xamarin.AndroidX.Navigation.Fragment",
      "Xamarin.AndroidX.Navigation.Runtime",
      "Xamarin.AndroidX.Navigation.Common"
    ]
  },
  {
    "group": "AndroidXCollection",
    "version": "1.6.0.1",
    "packages": [
      "Xamarin.AndroidX.Collection",
      "Xamarin.AndroidX.Collection.Ktx"
    ]
  },
  {
    "group": "AndroidXFragment",
    "version": "1.9.0",
    "packages": [
      "Xamarin.AndroidX.Fragment",
      "Xamarin.AndroidX.Fragment.Ktx"
    ]
  },
  {
    "group": "AndroidXLifecycle",
    "version": "2.11.0.1",
    "packages": [
      "Xamarin.AndroidX.Lifecycle.LiveData"
    ]
  },
  {
    "group": "Maui",
    "version": "10.0.130",
    "packages": [
      "Microsoft.Maui.Controls",
      "Microsoft.Maui.Graphics"
    ],
    "versionOverride": {
      "net10.0": "10.0.130",
      "net11.0": "11.0.20"
    }
  },
  {
    "group": "CSharpMarkup",
    "version": "7.1.0-dev.5",
    "packages": [
      "Uno.WinUI.Markup",
      "Uno.Extensions.Markup.Generators"
    ]
  },
  {
    "group": "Extensions",
    "version": "8.1.0-dev.129",
    "packages": [
      "Uno.Extensions.Authentication.WinUI",
      "Uno.Extensions.Authentication.MSAL.WinUI",
      "Uno.Extensions.Authentication.Oidc.WinUI",
      "Uno.Extensions.Configuration",
      "Uno.Extensions.Core.WinUI",
      "Uno.Extensions.Hosting.WinUI",
      "Uno.Extensions.Http.WinUI",
      "Uno.Extensions.Http.Refit",
      "Uno.Extensions.Http.Kiota",
      "Uno.Extensions.Aspire",
      "Uno.Extensions.Localization.WinUI",
      "Uno.Extensions.Logging.WinUI",
      "Uno.Extensions.Maui.WinUI",
      "Uno.Extensions.Maui.WinUI.Markup",
      "Uno.Extensions.Maui.WinUI.Runtime.Skia",
      "Uno.Extensions.Navigation.WinUI",
      "Uno.Extensions.Navigation.WinUI.Markup",
      "Uno.Extensions.Navigation.Toolkit.WinUI",
      "Uno.Extensions.Reactive.WinUI",
      "Uno.Extensions.Reactive.Messaging",
      "Uno.Extensions.Reactive.WinUI.Markup",
      "Uno.Extensions.Serialization.Http",
      "Uno.Extensions.Serialization.Refit",
      "Uno.Extensions.Logging.Serilog",
      "Uno.Extensions.Storage.WinUI",
      "Uno.HotTesting.Reactive"
    ]
  },
  {
    "group": "Toolkit",
    "version": "11.1.0-dev.31",
    "packages": [
      "Uno.Toolkit.WinUI",
      "Uno.Toolkit.WinUI.Cupertino",
      "Uno.Toolkit.WinUI.Material",
      "Uno.Toolkit.WinUI.Material.Markup",
      "Uno.Toolkit.WinUI.Markup",
      "Uno.Toolkit.Skia.WinUI",
      "Uno.Toolkit.WinUI.Simple"
    ]
  },
  {
    "group": "Themes",
    "version": "9.1.0-dev.67",
    "packages": [
      "Uno.Material.WinUI",
      "Uno.Material.WinUI.Markup",
      "Uno.Themes.WinUI.Markup",
      "Uno.Cupertino.WinUI",
      "Uno.Simple.WinUI",
      "Uno.Simple.WinUI.Markup"
    ]
  },
  {
    "group": "VlcNativeWindowsAssets",
    "version": "3.0.24",
    "packages": [
      "VideoLAN.LibVLC.Windows"
    ]
  },
  {
    "group": "MicrosoftWebView2",
    "version": "1.0.4370.26",
    "packages": [
      "Microsoft.Web.WebView2"
    ]
  },
  {
    "group": "AppMcp",
    "version": "2.1.0-dev.7",
    "packages": [
      "Uno.UI.App.Mcp"
    ]
  },
  {
    "group": "MauiCompatibility",
    "version": "10.0.130",
    "packages": [
      "Microsoft.Maui.Controls.Compatibility"
    ]
  },
  {
    "group": "HarfBuzzSharp",
    "version": "15.0.0.1",
    "packages": [
      "HarfBuzzSharp.NativeAssets.Android",
      "HarfBuzzSharp.NativeAssets.iOS",
      "HarfBuzzSharp.NativeAssets.tvOS",
      "HarfBuzzSharp.NativeAssets.Linux",
      "HarfBuzzSharp.NativeAssets.macOS",
      "HarfBuzzSharp.NativeAssets.Win32",
      "HarfBuzzSharp.NativeAssets.WebAssembly"
    ]
  },
  {
    "group": "UnoMaui",
    "version": "0.1.0-dev.10",
    "packages": [
      "Uno.Maui.Embedding",
      "Uno.Maui.Handlers"
    ]
  },
  {
    "group": "UnoRetarget",
    "version": "0.1.0-dev.10",
    "packages": [
      "Uno.WinUI.Retarget"
    ]
  },
  {
    "group": "Reactor",
    "version": "0.2.0-dev.8",
    "packages": [
      "Uno.Microsoft.UI.Reactor"
    ]
  },
  {
    "group": "hottesting",
    "version": "0.1.0-dev.225",
    "packages": [
      "Uno.HotTesting",
      "Uno.HotTesting.Extensions"
    ]
  }
]
```
