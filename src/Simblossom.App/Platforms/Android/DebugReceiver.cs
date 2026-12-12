#if SB_HOOKS
using Android.App;
using Android.Content;
using Simblossom.App.Debugging;

namespace Simblossom.App;

/// <summary>
/// Debug builds only: accepts set-up commands from adb so the UI can be checked without a person.
///   adb shell am broadcast -a com.devcrafthouse.simblossom.DEBUG -p com.devcrafthouse.simblossom --es cmd "coins 500"
/// This file is not compiled into Release builds.
/// </summary>
[BroadcastReceiver(Name = "com.devcrafthouse.simblossom.DebugReceiver", Enabled = true, Exported = true)]
[IntentFilter(["com.devcrafthouse.simblossom.DEBUG"])]
public class DebugReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        string? command = intent?.GetStringExtra("cmd");
        if (!string.IsNullOrWhiteSpace(command)) DebugCommandBus.Publish(command);
    }
}
#endif
