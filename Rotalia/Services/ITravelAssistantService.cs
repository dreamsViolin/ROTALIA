using Rotalia.Models;

namespace Rotalia.Services;

public interface ITravelAssistantService
{
    Task<string> GetResponseAsync(
        string userMessage,
        string cityName,
        Place? contextPlace,
        IReadOnlyList<ChatMessage> conversationHistory,
        CancellationToken cancellationToken = default
    );
}