namespace Ecourier;

/// <summary>
/// The channels and the capability set to register a participant with. A field that is not set is unchanged.
/// </summary>
public sealed record UpdateParticipantData
{
    /// <summary>
    /// Channels the participant should be registered on. Channels not listed are removed. Leave it unset to keep the
    /// current channels. At least one.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.DisallowNull]
    public IReadOnlyList<Channel>? Channels
    {
        get;
        init
        {
            field = value;
            HasChannels = true;
        }
    }

    internal bool HasChannels { get; private init; }

    /// <summary>
    /// The capability set to register the participant with, or null for the default. Leave it unset to keep the current
    /// set.
    /// </summary>
    public string? CapabilitySetId
    {
        get;
        init
        {
            field = value;
            HasCapabilitySetId = true;
        }
    }

    internal bool HasCapabilitySetId { get; private init; }

    internal static void Write(ModelWriter json, UpdateParticipantData value)
    {
        json.When(value.HasChannels).Values("channels", value.Channels);
        json.When(value.HasCapabilitySetId).String("capability_set_id", value.CapabilitySetId);
    }
}
