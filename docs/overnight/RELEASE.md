# Release checks (Phase 12.4)

Run on 12 Nov 2026 with `dotnet build Simblossom.sln -c Release` (succeeds; the APK is 32.7 MB).

## No INTERNET permission
`.\scripts\Check-Permissions.ps1` on `src/Simblossom.App/bin/Release/net10.0-android/com.koekemoer.simblossom-Signed.apk`:

```
package: com.koekemoer.simblossom
permission: com.koekemoer.simblossom.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION
PASS (no INTERNET).
```
The one permission listed is the app's own (Android adds it for non-exported receivers). The source has no network code: the only matches for `HttpClient`, `WebView` and friends are the generated global-using files. Debug builds are given INTERNET by the Android tooling for the debugger; Release is not.

## Dependencies
`.\scripts\Check-Dependencies.ps1`: every direct package reference is on the approved list (SPEC 3.2): `Microsoft.Maui.Controls`, `Microsoft.Maui.Graphics`, `Microsoft.Extensions.Logging.Debug`, and the three test packages. The app's whole tree is 114 packages: 21 `Microsoft.*`, 92 `Xamarin.*` (the AndroidX and Glide libraries MAUI itself needs on Android) and `GoogleGson` (pulled in by those). No analytics, ads, cloud or network libraries, no SkiaSharp, Newtonsoft, EF Core, SQLite or CommunityToolkit.

SPEC 12.4 says `dotnet list package --include-transitive` should show only Microsoft packages. It cannot, for the Xamarin/Google libraries above: they are transitive dependencies of `Microsoft.Maui.Controls` for Android, not choices of ours. The check script says so and fails on anything that is not framework.
