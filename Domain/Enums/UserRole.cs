using System.Text.Json.Serialization;

namespace desafioMyde.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
public enum UserRole
{
    Admin,
    Operator
}
