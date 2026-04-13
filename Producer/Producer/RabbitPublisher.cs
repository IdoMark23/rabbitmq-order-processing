using System.Text;
using System.Text.Json;
using RabbitMQ.Client;

public class RabbitPublisher : IDisposable
{
    //A TCP connection to RabbitMQ (created once for the whole app)
    private readonly IConnection _conn;

    //A logical channel used to publish messages
    private readonly IModel _channel;

    // Exchange configuration (must match the consumer)
    private const string ExchangeName = "orders";
    private const string RoutingKey = "orders.new";

    public RabbitPublisher()
    {
        // Configure connection to the RabbitMQ broker
        //var factory = new ConnectionFactory
        //{
        //    HostName = "localhost",
        //};
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBIT_HOST") ?? "localhost",
            UserName = Environment.GetEnvironmentVariable("RABBIT_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBIT_PASS") ?? "guest"
        };

        //Create a single TCP connection
        _conn = factory.CreateConnection();

        //Create a single channel
        _channel = _conn.CreateModel();

        //Declare a DIRECT exchange(idempotent).
        //durable=true so it survives broker restarts; autoDelete=false so it isn't deleted automatically.
        _channel.ExchangeDeclare(
              exchange: ExchangeName,
              type: ExchangeType.Direct,
              durable: true,
              autoDelete: false
          );
    }

    public void Publish(object payload)
    {
        //Convert payload (Order) to JSON string
        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        //Convert JSON to byte[]
        var body = Encoding.UTF8.GetBytes(json);

        //Publish the message into the exchange
        //routingKey is ignored for Fanout exchanges
        _channel.BasicPublish(
            exchange: ExchangeName,
            routingKey: RoutingKey,
            basicProperties: null,
            body: body
        );
    }

    public void Dispose()
    {
        // Close and clean the channel
        _channel?.Close();
        _channel?.Dispose();

        // Close and clean the connection
        _conn?.Close();
        _conn?.Dispose();
    }
}
