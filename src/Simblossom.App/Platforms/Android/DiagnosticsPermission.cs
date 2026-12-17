#if SB_DIAGNOSTICS
// Heap-snapshot builds only (-p:AndroidEnableProfiler=true, see Directory.Build.props): the diagnostics socket needs INTERNET.
// A Play bundle never has this; scripts/Build-Aab.ps1 refuses any bundle that requests INTERNET.
[assembly: Android.App.UsesPermission(Android.Manifest.Permission.Internet)]
#endif
