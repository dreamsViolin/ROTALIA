
namespace Rotalia.Models;

// Mesajın kim tarafından gönderildiğini belirtir.
public enum ChatMessageRole
{
    User,
    Assistant
}

public class ChatMessage
{
    // Mesajın göndereni.
    public ChatMessageRole Role { get; set; }

    // Mesajın metni.
    public string Content { get; set; } = string.Empty;

    // Mesajın gönderilme zamanı.
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
