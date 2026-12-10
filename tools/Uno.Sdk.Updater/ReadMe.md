# Uno.Sdk

The Uno.Sdk powers the Uno Platform Single Project, including the ability to implicitly and easily manage many commonly used NuGet Packages with your Uno Platform application. Below is a table of the MSBuild Properties which you can use to override the default versions provided by this version of the SDK. You will also find the full Package manifest to give you a better idea of the packages' versions, or to better understand which variable to use for the packages that you want to override.

<!-- The table below is generated from the "versionProperty" of each group in packages.json, or kept as
     written when no group has one. Other tools parse its rows, so keep their format: two cells, the
     property name (optionally followed by * or ** for a footnote) then its version, UnoVersion* first. -->
<!-- VersionProperties:Start -->

| MSBuild Property | Default Version |
|----------------|:---------------:|
| UnoVersion* | $Core$ |
| UnoExtensionsVersion | $Extensions$ |
| UnoToolkitVersion | $Toolkit$ |
| UnoThemesVersion | $Themes$ |
| UnoCSharpMarkupVersion | $CSharpMarkup$ |
| UnoReactorVersion | $Reactor$ |
| UnoHotTestingVersion | $hottesting$ |
| UnoWasmBootstrapVersion** | $WasmBootstrap$ |
| UnoLoggingVersion | $OSLogging$ |
| UnoCoreLoggingSingletonVersion | $CoreLogging$ |
| UnoDspTasksVersion | $Dsp$ |
| UnoResizetizerVersion | $Resizetizer$ |
| SkiaSharpVersion | $SkiaSharp$ |
| SvgSkiaVersion | $SvgSkia$ |
| WinAppSdkVersion | $WinAppSdk$ |
| WinAppSdkBuildToolsVersion | $WinAppSdkBuildTools$ |
| WinAppSdkBuildToolsWinAppVersion | $WinAppSdkBuildToolsWinApp$ |
| MicrosoftLoggingVersion** | $MicrosoftLoggingConsole$ |
| MicrosoftIdentityClientVersion | $MsalClient$ |
| CommunityToolkitMvvmVersion | $Mvvm$ |
| PrismVersion | $Prism$ |
| AndroidMaterialVersion | $AndroidMaterial$ |
| AndroidXSplashScreenVersion | $AndroidXSplashScreen$ |
| AndroidXAppCompatVersion | $AndroidXAppCompat$ |
| AndroidXRecyclerViewVersion | $AndroidXRecyclerView$ |
| AndroidXActivityVersion | $AndroidXActivity$ |
| AndroidXBrowserVersion | $AndroidXBrowser$ |
| AndroidXSwipeRefreshLayoutVersion | $AndroidXSwipeRefreshLayout$ |
| AndroidXLeanbackVersion | $AndroidXLeanback$ |
| AndroidXCarAppVersion | $AndroidXCarApp$ |
| AndroidXWearVersion | $AndroidXWear$ |
| AndroidXWearTilesVersion | $AndroidXWearTiles$ |
| AndroidXNavigationVersion | $AndroidXNavigation$ |
| AndroidXCollectionVersion | $AndroidXCollection$ |
| AndroidXFragmentVersion | $AndroidXFragment$ |
| AndroidXLifecycleVersion | $AndroidXLifecycle$ |
| MauiVersion** | $Maui$ |

<!-- VersionProperties:End -->

\* UnoVersion cannot be changed via MSBuild. You must change the SDK Version to change the UnoVersion.
\*\* This version may have a different version for .NET 11.0.

```json
$PackagesJson$
```
