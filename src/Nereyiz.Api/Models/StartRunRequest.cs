namespace Nereyiz.Api.Models;

// POST /runs isteğinin gövdesi.
// Örnek: { "playerId": "...", "mode": "daily" }
//    ya da { "playerId": "...", "mode": "typing", "kind": "flags", "region": "europe" }
public record StartRunRequest(Guid PlayerId, string Mode, string? Kind, string? Region);
