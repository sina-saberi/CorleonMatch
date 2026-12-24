using System.Windows;
using Forms = System.Windows.Forms;
using Drawing = System.Drawing;

namespace CorleonMatch.Agent.Desktop;

/// <summary>Manages the desktop notification area integration.</summary>
internal sealed class AgentTray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _status;
    private readonly Forms.ToolStripMenuItem _logs;
    private readonly Forms.ToolStripMenuItem _settings;
    private readonly Drawing.Icon _artwork;
    private bool _disposed;

    public AgentTray(Action open, Action logs, Action settings, Action exit,
        Func<(string Status, bool CanOpenLogs, bool CanOpenSettings)> getState)
    {
        var resource = System.Windows.Application.GetResourceStream(
            new Uri("pack://application:,,,/Assets/app-icon.ico"));
        using var stream = resource.Stream;
        using var source = new Drawing.Icon(stream);
        _artwork = (Drawing.Icon)source.Clone();
        _menu = new Forms.ContextMenuStrip
        {
            RightToLeft = Forms.RightToLeft.No,
            RenderMode = Forms.ToolStripRenderMode.System
        };
        _menu.Items.Add(new Forms.ToolStripMenuItem("CorleonMatch Agent") { Enabled = false });
        _status = new Forms.ToolStripMenuItem("Starting...") { Enabled = false };
        _menu.Items.Add(_status);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Open Agent", null, (_, _) => open());
        _logs = new Forms.ToolStripMenuItem("Live Logs", null, (_, _) => logs());
        _settings = new Forms.ToolStripMenuItem("Settings", null, (_, _) => settings());
        _menu.Items.Add(_logs);
        _menu.Items.Add(_settings);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        _menu.Items.Add("Exit", null, (_, _) => exit());
        _menu.Opening += (_, _) =>
        {
            var state = getState();
            _status.Text = state.Status;
            _logs.Enabled = state.CanOpenLogs;
            _settings.Enabled = state.CanOpenSettings;
        };
        _icon = new Forms.NotifyIcon
        {
            Icon = _artwork,
            Text = "CorleonMatch Agent",
            ContextMenuStrip = _menu,
            Visible = true
        };
        _icon.DoubleClick += (_, _) => open();
    }

    public void NotifyHidden()
    {
        if (_disposed) return;
        _icon.ShowBalloonTip(2500, "CorleonMatch Agent",
            "The Agent is still running in the system tray. Choose Exit to close it.",
            Forms.ToolTipIcon.Info);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
        _artwork.Dispose();
    }
}
