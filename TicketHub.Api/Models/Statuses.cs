using System.Text.Json.Serialization;

namespace TicketHub.Api.Models;

/// <summary>Status wydarzenia. W JSON-ie jako tekst, np. "Active".</summary>
[JsonConverter(typeof(JsonStringEnumConverter<EventStatus>))]
public enum EventStatus
{
    Active,    // trwa sprzedaż
    Terminated // wydarzenie już się odbyło
}

/// <summary>Status biletu.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<TicketStatus>))]
public enum TicketStatus
{
    Active,    // ważny, można wejść
    Used,      // ktoś już na niego wszedł
    Terminated // niewykorzystany, a wydarzenie już się odbyło
}
