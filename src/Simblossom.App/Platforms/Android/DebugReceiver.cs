#if DEBUG
using Android.App;
using Android.Content;
using Simblossom.App.Debugging;

namespace Simblossom.App;

/// <summary>
/// Debug builds only: accepts set-up commands from adb so the UI can be checked without a person.
///   adb shell am broadcast -a com.koekemoer.simblossom.DEBUG -p com.koekemoer.simblossom --es cmd "coins 500"
/// This file is not compiled into Release builds.
/// </summary>
[BroadcastReceiver(Name = "com.koekemoer.simblossom.DebugReceiver", Enabled = true, Exported = true)]
[IntentFilter(["com.koekemoer.simblossom.DEBUG"])]
public class DebugReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        string? command = intent?.GetStringExtra("cmd");
        if (!string.IsNullOrWhiteSpace(command)) DebugCommandBus.Publish(command);
    }
}
#endif
