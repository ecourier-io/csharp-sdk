namespace Ecourier;

/// <summary>The capability set a participant is registered with.</summary>
public sealed record ParticipantCapabilitySetData
{
    /// <summary>Unique identifier of the capability set.</summary>
    public required string Id { get; init; }

    /// <summary>Name of the capability set.</summary>
    public required string Name { get; init; }

    internal static ParticipantCapabilitySetData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.String("name"),
    };
}
