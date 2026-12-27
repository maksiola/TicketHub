using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TicketHub.Api.Services;

namespace TicketHub.Api.Controllers;

/// <summary>To, co wysyła frontend po kliknięciu „Kup”.</summary>
public class OrderRequest
{
    public required int EventId { get; init; }

    [EmailAddress, MaxLength(254)]
    public required string Email { get; init; }
}

public record OrderResponse(string OrderNumber);

/// <summary>Przyjmuje zakup i zamienia wynik na odpowiedź HTTP. Logika jest w OrderService.</summary>
[ApiController]
[Route("orders")]
public class OrderController(OrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> Buy(OrderRequest request)
    {
        try
        {
            var order = await orderService.BuyAsync(request.EventId, request.Email);
            return StatusCode(StatusCodes.Status201Created, new OrderResponse(order.Number));
        }
        catch (EventNotFoundException)
        {
            return NotFound(new { message = "Nie ma takiego wydarzenia" });
        }
        catch (SoldOutException)
        {
            return Conflict(new { message = "Bilety wyprzedane" });
        }
    }
}
