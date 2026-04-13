using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

[ApiController]
[Route("")]
public class OrdersController : ControllerBase
{
    private readonly RabbitPublisher _publisher;

    public OrdersController(RabbitPublisher publisher)
    {
        _publisher = publisher;
    }

    //POST /create-order
    //Body example: { "orderId": "1234", "numberOfItems": 3 }
    [HttpPost("create-order")]
    public IActionResult CreateOrder([FromBody] CreateOrderRequest req)
    {
        
        if (string.IsNullOrWhiteSpace(req.OrderId))
            return BadRequest("orderId is required.");

        if (req.NumberOfItems <= 0)
            return BadRequest("numberOfItems must be greater than 0.");

        //Build the order object as the assignment requires

        var order = BuildOrder(req.OrderId, req.NumberOfItems);

        //Publish to RabbitMQ
        _publisher.Publish(order);

        //Return 201 Created with a basic response
        return Created($"/create-order/{order.OrderId}", new
        {
            message = "Order created and sent to RabbitMQ",
            order = order
        });
    }


    //Build Order according to the schema 

    private static Order BuildOrder(string orderId, int numberOfItems)
    {
        var rand = new Random();
        var items = new List<OrderItem>();

        for (int i = 0; i < numberOfItems; i++)
        {
            items.Add(new OrderItem
            {
                ItemId = $"ITEM-{Guid.NewGuid():N}".Substring(0, 8),     // Unique
                Quantity = rand.Next(1, 5),                             // 1–4
                Price = Math.Round((decimal)(rand.NextDouble() * 90 + 10), 2) // random 10–100
            });
        }

        decimal total = items.Sum(i => i.Price * i.Quantity);

        return new Order
        {
            OrderId = orderId,
            CustomerId = $"CUST-{Guid.NewGuid():N}".Substring(0, 6),
            OrderDate = DateTime.UtcNow,  // will be ISO-8601 in JSON
            Items = items,
            TotalAmount = Math.Round(total, 2),
            Currency = "USD",      
            Status = "new"
        };
    }
}

public class CreateOrderRequest
{
    public string OrderId { get; set; } = "";
    public int NumberOfItems { get; set; }
}

public class Order
{
    public string OrderId { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public decimal TotalAmount { get; set; }
    public string Currency { get; set; } = "USD";
    public string Status { get; set; } = "new";
}

public class OrderItem
{
    public string ItemId { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}
