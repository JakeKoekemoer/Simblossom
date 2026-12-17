using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Infrastructure.Saves;

namespace Simblossom.App.Screens.System;

/// <summary>
/// "Back up my farm" (SPEC §3.8): pick a farm, and the phone's share sheet offers its JSON file (save it to Drive, send it
/// to yourself, keep it). Nothing is uploaded by the game; the player decides where the file goes.
/// </summary>
public sealed class BackupPanel : GameScreen
{
    private readonly VerticalStackLayout _slots = new() { Spacing = 8 };
    private readonly Label _note;

    public BackupPanel(ScreenHost host) : base("backup", host, isPanel: true)
    {
        _note = Ui.Text("", 12, Fonts.NunitoSemiBold, Palette.MutedText);
        _note.AutomationId = "backup.note";
        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(new VerticalStackLayout { Spacing = 0, Children = { Ui.Heading("Back up my farm", 20), Ui.Text("Pick a farm. You choose where the copy goes.", 12, Fonts.NunitoSemiBold, Palette.MutedText) } }, 0);
        header.Add(CloseButton("backup.close"), 1);
        Place(Ui.Panel("backup.panel", new VerticalStackLayout { Spacing = 10, Children = { header, _slots, _note } }, padding: new Thickness(20, 14)), 218, 52, 480, 300);
    }

    public override void OnShown(string? argument) => Refresh();

    private void Refresh()
    {
        _slots.ClearAndRelease();
        _note.Text = "";
        for (int slot = 1; slot <= SaveRepository.SlotCount; slot++)
        {
            int captured = slot;
            var meta = Game.Saves.Exists(slot) ? Game.Saves.ReadMetadata(slot) : null;
            string text = meta is null ? $"Slot {slot} · empty" : $"Slot {slot} · {meta.FarmName} · {meta.DateText}";
            var button = Ui.Button($"backup.slot{slot}", text, () => _ = Share(captured), meta is null ? ButtonKind.NotYet : ButtonKind.Option, fontSize: 13);
            _slots.Children.Add(button);
        }
    }

    private async Task Share(int slot)
    {
        if (!Game.Saves.Exists(slot))
        {
            Host.Toast("That slot is empty: there is nothing to back up.");
            return;
        }
        try
        {
            if (Game.Session is not null && Game.Slot == slot) Game.Save("backup");
            var loaded = Game.Saves.Load(slot);
            if (loaded.State is null)
            {
                Host.Toast(loaded.Message ?? "That farm could not be read.");
                return;
            }

            string farm = string.Concat(loaded.State.Player.FarmName.Where(char.IsLetterOrDigit));
            string path = global::System.IO.Path.Combine(FileSystem.CacheDirectory, $"SimBlossom-{(farm.Length == 0 ? "farm" : farm)}-{loaded.State.Date.Season}-{loaded.State.Date.Day}.json");
            await File.WriteAllTextAsync(path, SaveRepository.Serialize(loaded.State));
            _note.Text = "Choose where to keep the copy.";
            await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareFileRequest("SimBlossom backup", new ShareFile(path)));
        }
        catch (Exception e)
        {
            Diagnostics.Error("Backup", e);
            Host.Toast("The backup could not be shared. Your farm is safe.");
        }
    }
}

/// <summary>
/// "Restore a backup": pick a backup file with the phone's file picker, check that it is a SimBlossom farm, then choose
/// the slot to put it in (a letter card with three slot buttons; a full slot asks twice).
/// </summary>
public sealed class RestorePanel : GameScreen
{
    private readonly VerticalStackLayout _body = new() { Spacing = 8 };
    private string? _json;
    private int _confirmSlot;

    public RestorePanel(ScreenHost host) : base("restore", host, isPanel: true)
    {
        var header = new Grid { ColumnSpacing = 8 };
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        header.Add(Ui.Heading("Restore a backup", 20), 0);
        header.Add(CloseButton("restore.close"), 1);
        Place(Ui.Panel("restore.panel", new VerticalStackLayout { Spacing = 10, Children = { header, _body } }, padding: new Thickness(20, 14)), 218, 40, 480, 330);
    }

    public override void OnShown(string? argument)
    {
        _json = null;
        _confirmSlot = 0;
        Refresh();
    }

    private void Refresh()
    {
        _body.ClearAndRelease();
        if (_json is null)
        {
            _body.Children.Add(Ui.Text("Pick a SimBlossom backup file from your phone. Nothing changes until you choose a slot.", 13, Fonts.NunitoSemiBold));
            _body.Children.Add(Ui.Button("restore.choose", "Choose a file", () => _ = Pick(), ButtonKind.Main));
            return;
        }

        _body.Children.Add(Ui.Text("Restore this backup into which slot?", 14, Fonts.NunitoExtraBold));
        for (int slot = 1; slot <= SaveRepository.SlotCount; slot++)
        {
            int captured = slot;
            var meta = Game.Saves.Exists(slot) ? Game.Saves.ReadMetadata(slot) : null;
            string text = meta is null ? $"Slot {slot} · empty" : _confirmSlot == slot ? $"Tap again to replace {meta.FarmName}" : $"Slot {slot} · {meta.FarmName} (replace)";
            _body.Children.Add(Ui.Button($"restore.slot{slot}", text, () => Into(captured, meta is not null), meta is null ? ButtonKind.Option : _confirmSlot == slot ? ButtonKind.Suggested : ButtonKind.Option, fontSize: 13));
        }
        _body.Children.Add(Ui.Button("restore.cancel", "Cancel", () => Host.ClosePanel(), ButtonKind.Option, fontSize: 13));
    }

    private async Task Pick()
    {
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choose a SimBlossom backup" });
            if (file is null) return; // cancelled
            using var stream = await file.OpenReadAsync();
            using var reader = new StreamReader(stream);
            string json = await reader.ReadToEndAsync();

            try
            {
                Game.Saves.Parse(json);
            }
            catch (Exception e) when (e is SaveFormatException or global::System.Text.Json.JsonException or InvalidOperationException)
            {
                Host.Toast("That file isn't a SimBlossom backup, or it is damaged. Nothing was changed.");
                return;
            }
            _json = json;
            Refresh();
            Host.Report();
        }
        catch (Exception e)
        {
            Diagnostics.Error("Restore pick", e);
            Host.Toast("The file could not be opened. Nothing was changed.");
        }
    }

    private void Into(int slot, bool occupied)
    {
        if (_json is null) return;
        if (occupied && _confirmSlot != slot)
        {
            _confirmSlot = slot;
            Refresh();
            Host.Report();
            return;
        }

        try
        {
            if (occupied) Game.Saves.Delete(slot, "before restore"); // the old farm is kept in the backups folder
            Game.Saves.Import(slot, _json);
            Host.Toast($"Restored into slot {slot}. Choose it on the title screen to play.");
            Host.ClosePanel();
        }
        catch (Exception e)
        {
            Diagnostics.Error("Restore import", e);
            Host.Toast("The backup could not be restored. Nothing was changed.");
        }
    }
}
