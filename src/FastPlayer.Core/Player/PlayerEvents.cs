namespace FastPlayer.Core.Player;

public sealed class PlayerEvents
{
    public event EventHandler? EndFile;
    public event EventHandler<string>? LogMessage;

    public PlayerEvents(MpvPlayerService service)
    {
        service.EndFile += (_, _) => EndFile?.Invoke(this, EventArgs.Empty);
        service.LogMessage += (_, m) => LogMessage?.Invoke(this, m);
    }
}