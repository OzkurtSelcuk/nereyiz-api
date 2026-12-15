namespace Nereyiz.Api.Models;

// POST /runs isteğinin gövdesi.
// Örnek: { "mode": "daily" } ya da { "mode": "typing", "kind": "flags", "region": "europe" }
public record StartRunRequest(string Mode, string? Kind, string? Region);
