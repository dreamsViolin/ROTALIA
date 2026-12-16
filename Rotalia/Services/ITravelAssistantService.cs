
using Rotalia.Models;

namespace Rotalia.Services;

public interface ITravelAssistantService
{
    Task<string> GetResponseAsync(
        string userMessage,
        int cityId,
        IReadOnlyList<ChatMessage> conversationHistory,
        CancellationToken cancellationToken = default
    );
}
