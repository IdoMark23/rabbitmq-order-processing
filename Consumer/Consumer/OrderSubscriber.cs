using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public class OrderSubscriber : BackgroundService
{
    private readonly OrderStore _store;

    private IConnection? _conn;  // TCP connection to RabbitMQ
    private IModel? _channel;    // logical channel for consuming messages

    // Exchange & Queue configuration (must match the producer)
    private const string ExchangeName = "orders";      // direct exchange
    private const string QueueName = "orders.q1";      // this service's queue
    private const string RoutingKey = "orders.new";    // messages to consume

    public OrderSubscriber(OrderStore store) => _store = store;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //var factory = new ConnectionFactory
        //{
        //    HostName = "127.0.0.1",
        //    Port = 5672,
        //    UserName = "guest",
        //    Password = "guest",
        //    VirtualHost = "/",
        //    DispatchConsumersAsync = true,
        //    AutomaticRecoveryEnabled = true,
        //    NetworkRecoveryInterval = TimeSpan.FromSeconds(3)
        //};

        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBIT_HOST") ?? "localhost",
            UserName = Environment.GetEnvironmentVariable("RABBIT_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBIT_PASS") ?? "guest",
            VirtualHost = Environment.GetEnvironmentVariable("RABBIT_VHOST") ?? "/",
            DispatchConsumersAsync = true,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(3)
        };


        Console.WriteLine("[OrderService] Connecting to RabbitMQ ...");
        _conn = factory.CreateConnection("order-service-conn");
        _channel = _conn.CreateModel();

        _channel.ExchangeDeclare("orders", ExchangeType.Direct, durable: true, autoDelete: false);
        _channel.QueueDeclare("orders.q1", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("orders.q1", "orders", "orders.new");

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.Received += OnMessageReceivedAsync;

        _channel.BasicConsume(queue: "orders.q1", autoAck: true, consumer: consumer);

        Console.WriteLine("[OrderService] Listening for orders on 'orders.new' ...");
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }


    private Task OnMessageReceivedAsync(object sender, BasicDeliverEventArgs ea)
    {
        try
        {
            // Decode the JSON payload
            var json = Encoding.UTF8.GetString(ea.Body.Span);

            // Deserialize into the same Order model the producer sends
            var order = JsonSerializer.Deserialize<Order>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (order != null)
            {
                // 1) Calculate shipping cost = 2% of totalAmount
                var shipping = Math.Round(order.TotalAmount * 0.02m, 2);

                // 2) Log 
                Console.WriteLine($"[OrderService] Received order {order.OrderId} | total={order.TotalAmount} | shipping={shipping}");

                // 3) Store in memory including the shipping cost
                _store.Save(order.OrderId, new StoredOrder
                {
                    Order = order,
                    ShippingCost = shipping,
                });
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("[OrderService] Failed to process message: " + ex.Message);
        }

        return Task.CompletedTask;
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _channel?.Close();
        _conn?.Close();
        return Task.CompletedTask;
    }
}
