using Domain.Interfaces;
using Infrastructure;
using Infrastructure.Payments;
using Infrastructure.Shipping;
using Microsoft.Win32;
using OrderProcessing.Application.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

// ✅ Register DbContext (use InMemory for demo)
//builder.Services.AddDbContext<OrderDbContext>(options =>
//    options.UseInMemoryDatabase("OrdersDb"));

// ✅ Register Generic Repository
builder.Services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));


// ✅ Register Payment Processors (Strategy)
builder.Services.AddScoped<CreditCardProcessor>();
builder.Services.AddScoped<PayPalProcessor>();

// ✅ Register Payment Processor Resolver
//builder.Services.AddScoped<IPaymentProcessorResolver, PaymentProcessorResolver>();

// ✅ Register Decorator (for cross-cutting, e.g. Logging)
// if using Scrutor NuGet package → services.Decorate<IPaymentProcessor, LoggingPaymentDecorator>();
// Without Scrutor, we can manually wrap inside OrderService.

// ✅ Register Shipping Providers + Factory (Factory pattern)
builder.Services.AddScoped<DhlProvider>();
builder.Services.AddScoped<FedExProvider>();
builder.Services.AddScoped<IShippingFactory, ShippingFactory>();

// ✅ Register Application Service (OrderService)
builder.Services.AddScoped<OrderService>();

// ✅ Add Logging
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddConsole();
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
