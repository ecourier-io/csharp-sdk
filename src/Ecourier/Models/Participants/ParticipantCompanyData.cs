namespace Ecourier;

/// <summary>The company a participant is registered for.</summary>
public sealed record ParticipantCompanyData
{
    /// <summary>Unique identifier of the company.</summary>
    public required string Id { get; init; }

    /// <summary>Legal name of the company.</summary>
    public required string Name { get; init; }

    internal static ParticipantCompanyData Read(ModelReader json) => new()
    {
        Id = json.String("id"),
        Name = json.String("name"),
    };
}
