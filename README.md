# RabbitMQ Order Processing

A C# and ASP.NET Core example of asynchronous order processing. A producer accepts orders over HTTP and publishes JSON messages to a RabbitMQ direct exchange. A separate consumer calculates shipping costs, stores processed orders in memory, and makes them available through a lookup endpoint.

## Request flow

1. Send an order to the producer via `POST /create-order`.
2. RabbitMQ routes the message to the consumer's queue.
3. Retrieve the processed order and its shipping cost with `GET /order-details/{orderId}` on the consumer.

## Where to start

- [Producer API](Producer/Producer/OrdersController.cs) and [RabbitMQ publisher](Producer/Producer/RabbitPublisher.cs)
- [Background subscriber](Consumer/Consumer/OrderSubscriber.cs) and [order lookup API](Consumer/Consumer/OrderDetailsController.cs)
- Docker Compose configurations for the [producer](docker-compose-producer.yml) and [consumer](docker-compose-consumer.yml)
