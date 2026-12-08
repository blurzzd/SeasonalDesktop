namespace Solstice.Core.Models;

/// <summary>
/// Represents a visible desktop surface (window top edge or taskbar) in monitor-local DIP/pixel coordinates.
/// </summary>
public readonly record struct SurfaceRect(
    nint Hwnd,
    float Left,
    float Top,
    float Right,
    float Bottom,
    float VelocityX,
    float VelocityY,
    bool IsTaskbar)
{
    public float Width => Right - Left;
    public float Height => Bottom - Top;
    public bool IsValid => Width > 20f && Height > 4f;
}

public sealed class MonitorInfoModel
{
    public string DeviceId { get; set; } = "";
    public string FriendlyName { get; set; } = "";
    public bool IsPrimary { get; set; }
    public int BoundsLeft { get; set; }
    public int BoundsTop { get; set; }
    public int BoundsWidth { get; set; }
    public int BoundsHeight { get; set; }
    public int WorkLeft { get; set; }
    public int WorkTop { get; set; }
    public int WorkWidth { get; set; }
    public int WorkHeight { get; set; }
    public float DpiScale { get; set; } = 1.0f;
}
