namespace Nereyiz.Api.Models;

// POST /runs/{id}/finish isteğinin gövdesi. Örnek: { "score": 7 }
public record FinishRunRequest(int Score);
