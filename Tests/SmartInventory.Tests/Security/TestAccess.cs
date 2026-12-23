using System.Security.Claims;
using Api.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace SmartInventory.Tests.Security;

/// <summary>Visitantes de prueba: anónimo, cliente, asesor y el servicio del chatbot.</summary>
internal static class TestAccess
{
    public const string ServiceKey = "clave-de-prueba-del-chatbot";

    public static IConfiguration Config(string? serviceKey = ServiceKey) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = "secreto-de-prueba-con-mas-de-32-caracteres",
            ["Chatbot:ServiceApiKey"] = serviceKey,
        }).Build();

    public static ChatSessionKeys Keys() => new(Config());

    public static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    public static ClaimsPrincipal User(int id, string role) => new(new ClaimsIdentity(
        [new Claim("nameid", id.ToString()), new Claim("role", role)], "test", ClaimTypes.Name, "role"));

    public static T As<T>(this T controller, ClaimsPrincipal user, string? apiKey = null) where T : ControllerBase
    {
        var http = new DefaultHttpContext { User = user };
        if (apiKey is not null) http.Request.Headers[ServiceAccess.Header] = apiKey;
        controller.ControllerContext = new ControllerContext { HttpContext = http };
        return controller;
    }
}
