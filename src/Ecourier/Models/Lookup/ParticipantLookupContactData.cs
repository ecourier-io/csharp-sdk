namespace Ecourier;

/// <summary>A contact on the business card of a participant that was looked up.</summary>
public sealed record ParticipantLookupContactData
{
    /// <summary>What the contact is for, as the business card words it, when given.</summary>
    public required string? Type { get; init; }

    /// <summary>The name of the person or department, when given.</summary>
    public required string? Name { get; init; }

    /// <summary>The contact's phone number, when given.</summary>
    public required string? PhoneNumber { get; init; }

    /// <summary>The contact's email address, when given.</summary>
    public required string? Email { get; init; }

    internal static ParticipantLookupContactData Read(ModelReader json) => new()
    {
        Type = json.OptionalString("type"),
        Name = json.OptionalString("name"),
        PhoneNumber = json.OptionalString("phoneNumber"),
        Email = json.OptionalString("email"),
    };
}
