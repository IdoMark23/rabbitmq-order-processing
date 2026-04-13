var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddSingleton<OrderStore>();

builder.Services.AddHostedService<OrderSubscriber>();

var app = builder.Build();

app.MapControllers();

app.Run();
