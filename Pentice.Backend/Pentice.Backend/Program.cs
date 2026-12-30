using Pentice.Backend.Controllers;
using Pentice.Backend.Domain;
using Pentice.Backend.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<GuestStubState>();
builder.Services.AddSingleton<ICodeGenerator, AlphanumericCodeGenerator>();
builder.Services.AddSingleton<IRetryPolicy, ExponentialRetryPolicy>();
builder.Services.AddSingleton<IBookingStore, FileBookingStore>();

builder.Services.AddHttpClient<IDeliveryChannel, HttpGuestDeliveryChannel>()
    .ConfigureHttpClient(client =>
    {
        client.BaseAddress = new Uri("http://localhost:5000");
        client.Timeout = TimeSpan.FromSeconds(5);
    });

builder.Services.AddHostedService<DeliveryBackgroundWorker>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

public partial class Program { }