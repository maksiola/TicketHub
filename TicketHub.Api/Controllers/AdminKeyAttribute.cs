using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TicketHub.Api.Controllers;

/// <summary>Wpuszcza tylko zapytania z poprawnym kluczem w nagłówku X-Admin-Key.</summary>
/// <remarks>
/// API jest dostępne z internetu przez load balancer, więc bez klucza każdy mógłby
/// usunąć wydarzenie. Gdy klucz nie jest ustawiony, panel jest zamknięty dla wszystkich.
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public class AdminKeyAttribute : Attribute, IAuthorizationFilter
{
    public const string HeaderName = "X-Admin-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expected = context.HttpContext.RequestServices.GetRequiredService<IConfiguration>()["AdminKey"];
        var given = context.HttpContext.Request.Headers[HeaderName].ToString();

        // FixedTimeEquals porównuje zawsze tak samo długo, więc z czasu odpowiedzi
        // nie da się odgadnąć kolejnych znaków klucza.
        var allowed = !string.IsNullOrEmpty(expected) && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));

        if (!allowed) context.Result = new UnauthorizedResult();
    }
}
