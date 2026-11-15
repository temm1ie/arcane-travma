using Robust.Shared.GameStates;

namespace Content.Arcane.Shared.Botany;

/// <summary>
/// Marks a hydroponics tray that can be upgraded into a Gaia tray by pouring earth blood into it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(fieldDeltas: true)]
public sealed partial class GaiaTrayComponent : Component
{
    /// <summary>
    /// Whether the tray has been upgraded into a Gaia tray.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Upgraded;

    /// <summary>
    /// How much earth blood must be poured into the tray to upgrade it.
    /// </summary>
    [DataField]
    public float EarthBloodRequired = 15f;

    /// <summary>
    /// Total earth blood added to the tray so far, including reagent that has since decayed.
    /// </summary>
    [DataField]
    public float EarthBloodAccumulated;

    /// <summary>
    /// Earth blood amount seen on the last transfer or tray update, used to accumulate additions.
    /// </summary>
    [DataField]
    public float LastEarthBloodQuantity;
}
