using Microsoft.Maui.Controls.Shapes;
using Simblossom.App.Controls;
using Simblossom.App.Shell;
using Simblossom.Contracts;
using Simblossom.Domain.Story;

namespace Simblossom.App.Screens.Story;

/// <summary>
/// A story scene (Appendix D3 "Letter / note card", "Resident chat"): one line at a time, in the speaker's style.
/// A resident has a portrait; the farmer's thoughts are in italics; narration is plain; a letter is on paper.
/// Choices are offered under the line and disappear once used; the scene ends with "Done".
/// </summary>
public sealed class SceneScreen : GameScreen
{
    private readonly Label _speaker, _text;
    private readonly AssetIcon _portrait;
    private readonly VerticalStackLayout _choices = new() { Spacing = 6 };
    private readonly UiButton _next;
    private readonly Border _card;
    private readonly Grid _body = new() { ColumnSpacing = 14 };

    private SceneDef? _scene;
    private int _line;
    private IReadOnlyList<LineDef>? _reply;
    private int _replyIndex;
    private int _replyChoice;
    private readonly HashSet<int> _spoken = [];
    private int _voiceToken;
    private double _voiceDelay;

    public SceneScreen(ScreenHost host) : base("scene", host, isPanel: true)
    {
        _portrait = new AssetIcon("portraits/farmer_default", 110) { VerticalOptions = LayoutOptions.Start };
        _speaker = Ui.Text("", 12.5, Fonts.NunitoExtraBold, Palette.MutedText);
        _speaker.AutomationId = "scene.speaker";
        _text = Ui.Text("", 15.5, Fonts.NunitoSemiBold);
        _text.AutomationId = "scene.text";
        _next = Ui.Button("scene.next", "Next ›", Advance, ButtonKind.Main);

        _body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        _body.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        _body.Add(_portrait, 0);
        _body.Add(new VerticalStackLayout { Spacing = 6, Children = { _speaker, _text } }, 1);

        var content = new VerticalStackLayout { Spacing = 10, Children = { _body, _choices, _next } };
        _card = Ui.Panel("scene.card", new ScrollView { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Never, MaximumHeightRequest = 300 }, padding: new Thickness(22, 16));
        Place(_card, 158, 52, 600, 330);
    }

    protected override bool CloseOnOutsideTap => false;

    public override bool OnBack()
    {
        Advance();
        return true;
    }

    public override void OnShown(string? argument)
    {
        _scene = Game.Session?.Scene(argument ?? "");
        _line = 0;
        _reply = null;
        _spoken.Clear();
        _voiceDelay = 0;
        if (_scene is null)
        {
            Host.ClosePanel();
            return;
        }
        Render();
    }

    private LineDef? Current =>
        _scene is null ? null : _reply is not null ? _reply[_replyIndex] : _line < _scene.Lines.Count ? _scene.Lines[_line] : null;

    private void Render()
    {
        var session = Game.Session;
        var line = Current;
        if (session is null || line is null || _scene is null)
        {
            Finish();
            return;
        }

        bool letter = line.Speaker == "letter", thought = line.Speaker == "farmer", narration = line.Speaker == "narration";
        string text = session.Say(line.Text);

        _text.Text = text;
        _text.FontAttributes = thought ? FontAttributes.Italic : FontAttributes.None;
        _text.FontFamily = letter ? Fonts.FrauncesBold : Fonts.NunitoSemiBold;
        _text.FontSize = (letter ? 14.5 : 15.5) * Ui.TextScale;
        _text.HorizontalTextAlignment = narration ? TextAlignment.Center : TextAlignment.Start;
        _card.BackgroundColor = letter ? Color.FromArgb("#F9EFCF") : Palette.Page;

        var resident = session.Content.Residents.GetValueOrDefault(line.Speaker);
        _speaker.Text = letter ? "A LETTER" : thought ? "You think" : narration ? "" : resident?.Name ?? "";
        _speaker.IsVisible = _speaker.Text.Length > 0;
        _portrait.IsVisible = resident is not null || thought;
        if (resident is not null) _portrait.Key = resident.Portrait;
        else if (thought) _portrait.Key = "portraits/farmer_default";
        _body.ColumnSpacing = _portrait.IsVisible ? 14 : 0;

        // Choices of the line itself (not of a reply that is being read).
        _choices.ClearAndRelease();
        bool lastLine = _reply is null && _line >= _scene.Lines.Count - 1;
        if (_reply is null && line.Choices is { Count: > 0 })
        {
            for (int i = 0; i < line.Choices.Count; i++)
            {
                if (StoryService.ChoiceUsed(session.State, _scene.Id, _line, i)) continue;
                int index = i;
                _choices.Children.Add(Ui.Button($"scene.choice.{i}", session.Say(line.Choices[i].Text), () => Pick(index), ButtonKind.Suggested, fontSize: 14));
            }
        }

        // The voice: each line is spoken once (coming back to the line's choices after a reply does not repeat it).
        int key = _line * 1000 + (_reply is null ? 0 : 1 + _replyChoice * 10 + _replyIndex);
        if (_spoken.Add(key)) Voice(line, text, _voiceDelay);
        _voiceDelay = 0;

        bool lastReply = _reply is not null && _replyIndex >= _reply.Count - 1;
        _next.Text = _choices.Children.Count > 0 ? "Carry on ›" : _reply is not null && !lastReply ? "Next ›" : lastLine && _reply is null ? "Done" : "Next ›";
        Host.Report();
    }

    private void Pick(int choice)
    {
        var session = Game.Session;
        if (session is null || _scene is null) return;

        var picked = _scene.Lines[_line].Choices![choice];
        session.Execute(new PickChoice(_scene.Id, _line, choice));

        // The farmer says what they picked; a reply waits until they have finished.
        var said = new LineDef("farmer", session.Say(picked.Text));
        Voice(said, said.Text, 0);
        _voiceDelay = picked.Reply is { Count: > 0 } ? VoiceSeconds(said.Text) + 0.3 : 0;

        if (picked.Reply is { Count: > 0 })
        {
            _reply = picked.Reply;
            _replyIndex = 0;
            _replyChoice = choice;
        }
        Render();
    }

    private string FarmerFace => Game.Session?.State.Player.Look.Face ?? "woman";

    private double VoiceSeconds(string text) => Simblossom.Audio.Speech.EstimateSeconds(text, Simblossom.Audio.Voices.ForFarmer(FarmerFace));

    /// <summary>Speaks a line in its speaker's voice (the farmer's thoughts and choices a little softer), after an optional wait.</summary>
    private void Voice(LineDef line, string text, double delay)
    {
        var audio = Host.Audio;
        if (audio is null) return;
        int token = ++_voiceToken;
        float gain = line.Speaker == "farmer" ? 0.75f : 1f;
        string face = FarmerFace;
        if (delay <= 0.01)
        {
            audio.Speak(line.Speaker, text, face, gain);
            return;
        }
        Dispatcher.DispatchDelayed(TimeSpan.FromSeconds(delay), () =>
        {
            if (token == _voiceToken) audio.Speak(line.Speaker, text, face, gain);
        });
    }

    private void Advance()
    {
        if (_scene is null) return;
        Host.Audio?.Play(Simblossom.Audio.Sound.PageTurn);
        _voiceToken++; // a reply still waiting to be spoken is dropped
        Host.Audio?.StopSpeaking();

        if (_reply is not null)
        {
            _replyIndex++;
            if (_replyIndex >= _reply.Count) _reply = null; // back to the line and its remaining choices
            else
            {
                Render();
                return;
            }
            // After a reply: if nothing is left to pick, move on; otherwise show the line's choices again.
            var session = Game.Session;
            var choices = _scene.Lines[_line].Choices;
            bool anyLeft = session is not null && choices is not null && Enumerable.Range(0, choices.Count).Any(i => !StoryService.ChoiceUsed(session.State, _scene.Id, _line, i));
            if (anyLeft)
            {
                Render();
                return;
            }
        }

        _line++;
        if (_line >= _scene.Lines.Count) Finish();
        else Render();
    }

    private void Finish()
    {
        var session = Game.Session;
        string? id = _scene?.Id;
        _scene = null;
        _voiceToken++;
        if (session is not null && id is not null) session.Execute(new FinishScene(id));
        Host.ClosePanel();
        Host.SceneFinished();
    }
}
