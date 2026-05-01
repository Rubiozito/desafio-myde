using System.Text.Json.Serialization;

namespace desafioMyde.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<ProposalStatus>))]
public enum ProposalStatus
{
    Pending,
    Processing,
    Simulated,
    SimulationFailed,
    Submitted,
    Approved,
    Rejected,
    Cancelled
}
