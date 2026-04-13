using Microsoft.AspNetCore.Mvc;

// Read API to retrieve stored orders including the computed shipping cost
[ApiController]
[Route("")]
public class OrderDetailsController : ControllerBase
{
    private readonly OrderStore _store;

    public OrderDetailsController(OrderStore store) => _store = store;

    // GET /order-details/{orderId}
    // Returns: order + shippingCost
    [HttpGet("order-details/{orderId}")]
    public IActionResult GetOrder(string orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            return BadRequest("orderId is required.");

        if (_store.TryGet(orderId, out var stored))
        {
            // Shape the response to clearly include shipping
            return Ok(new
            {
                order = stored.Order,
                shippingCost = stored.ShippingCost,
            });
        }

        return NotFound("order not found.");

    }
}
