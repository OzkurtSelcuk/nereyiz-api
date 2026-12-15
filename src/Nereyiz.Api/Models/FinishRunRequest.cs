namespace Nereyiz.Api.Models;

// POST /runs/{id}/finish isteğinin gövdesi. Örnek: { "score": 7, "nickname": "Selçuk" }
// Takma ad verilirse skor hemen sıralamaya eklenir; verilmezse sonra /publish ile eklenebilir.
public record FinishRunRequest(int Score, string? Nickname);

// POST /runs/{id}/publish isteğinin gövdesi. Örnek: { "nickname": "Selçuk" }
public record PublishRunRequest(string Nickname);
