using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Api.Security
{
    /// <summary>
    /// Emite y comprueba la llave de cada conversación: el número de sesión más una firma.
    /// El número solo es secuencial y se puede adivinar; la firma no.
    /// </summary>
    public sealed class ChatSessionKeys
    {
        private readonly byte[] _key;

        public ChatSessionKeys(IConfiguration configuration)
        {
            var secret = configuration["Jwt:Secret"];
            if (string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException("Falta configurar Jwt:Secret.");

            // Clave derivada: la firma de los chats nunca sirve como firma de un JWT.
            _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), "chat-session-key"u8);
        }

        public string Issue(int sessionId) => $"{sessionId}.{WebEncoders.Base64UrlEncode(Sign(sessionId))}";

        public bool TryRead(string? key, out int sessionId)
        {
            sessionId = 0;
            var parts = key?.Split('.');
            if (parts is not { Length: 2 } || !int.TryParse(parts[0], out var id))
                return false;

            var expected = Encoding.ASCII.GetBytes(WebEncoders.Base64UrlEncode(Sign(id)));
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(parts[1]), expected))
                return false;

            sessionId = id;
            return true;
        }

        private byte[] Sign(int sessionId) =>
            HMACSHA256.HashData(_key, Encoding.ASCII.GetBytes(sessionId.ToString()));
    }
}
