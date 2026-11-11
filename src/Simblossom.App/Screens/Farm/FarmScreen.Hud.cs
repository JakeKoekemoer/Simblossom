using Simblossom.Contracts;

namespace Simblossom.App.Screens.Farm;

public sealed partial class FarmScreen
{
    private void BuildHud()
    {
    }

    private void RefreshHud()
    {
    }

    private void CloseCards()
    {
        Canvas.Scene.SelectedPlotId = null;
    }

    private void SelectPlot(string plotId)
    {
        Canvas.Scene.SelectedPlotId = plotId;
    }

    private void OnArrived(TargetId target)
    {
    }

    private void ShowToast(string text) => Debugging.UiProbe.Toast(text);

    private string[] OpenPanels() => [];

    private void ReportControls(double density)
    {
    }
}
