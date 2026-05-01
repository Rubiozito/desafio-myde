using System.Text.Json.Serialization;

namespace desafioMyde.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ProposalType>))]
public enum ProposalType
{
    Simulacao,
    Proposta
}
