using Robust.Shared.Serialization;

namespace Content.Arcane.Shared.Botany;

/// <summary>
/// Appearance data keys used by the Gaia tray visualizer.
/// </summary>
[Serializable, NetSerializable]
public enum GaiaTrayVisuals
{
    /// <summary>
    /// Whether the tray has been upgraded into a Gaia tray.
    /// </summary>
    IsGaia,
}
