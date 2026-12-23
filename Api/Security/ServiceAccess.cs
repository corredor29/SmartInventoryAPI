using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Api.Security
{
    /// <summary>
    /// Reconoce al servicio del chatbot por su clave (cabecera X-Api-Key, valor Chatbot:ServiceApiKey).
    /// Sin clave configurada, ningún servicio entra.
    /// </summary>
    public sealed class ServiceAccess
    {
        public const string Header = "X-Api-Key";
        private readonly string? _key;

        public ServiceAccess(IConfiguration configuration) => _key = configuration["Chatbot:ServiceApiKey"];

        public bool IsChatbot(HttpRequest request) =>
            !string.IsNullOrWhiteSpace(_key)
            && CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(request.Headers[Header].ToString()),
                Encoding.UTF8.GetBytes(_key));
    }

    public static class StaffExtensions
    {
        /// <summary>Administradores y asesores.</summary>
        public static bool IsStaff(this ClaimsPrincipal? user) =>
            user is not null && (user.IsInRole("Administrador") || user.IsInRole("Asesor"));
    }
}
