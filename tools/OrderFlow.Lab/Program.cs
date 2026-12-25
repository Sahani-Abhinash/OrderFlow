using Confluent.Kafka;
using OrderFlow.Contracts;
using OrderFlow.Lab;

// A learning tool for this computer only. It is not part of the OrderFlow system.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<KafkaReader>();
foreach (var service in new[] { "Orders", "Inventory" })
{
    var url = builder.Configuration[$"Services:{service}"]!;
    builder.Services.AddHttpClient(service, client =>
    {
        client.BaseAddress = new Uri(url);
        client.Timeout = TimeSpan.FromSeconds(20);
    });
}

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/status", async (KafkaReader kafka, IHttpClientFactory clients) =>
{
    var orders = IsHealthy(clients, "Orders");
    var inventory = IsHealthy(clients, "Inventory");
    var kafkaUp = Task.Run(kafka.IsUp);
    return new { orders = await orders, inventory = await inventory, kafka = await kafkaUp };
});

// The browser may only call the site it came from, so these requests are passed on to the services
app.MapPost("/api/orders", (HttpRequest request, IHttpClientFactory clients) =>
    Forward(request, clients, "Orders", "/orders"));
app.MapGet("/api/orders/{id:guid}", (Guid id, HttpRequest request, IHttpClientFactory clients) =>
    Forward(request, clients, "Orders", $"/orders/{id}"));
app.MapPut("/api/stock/{id:guid}", (Guid id, HttpRequest request, IHttpClientFactory clients) =>
    Forward(request, clients, "Inventory", $"/stock/{id}"));
app.MapGet("/api/stock/{id:guid}", (Guid id, HttpRequest request, IHttpClientFactory clients) =>
    Forward(request, clients, "Inventory", $"/stock/{id}"));

app.MapGet("/api/topics/{topic}", async (string topic, KafkaReader kafka) =>
    topic is Topics.Orders or Topics.Inventory
        ? await FromKafka(() => Task.Run(() => kafka.ReadLatest(topic)))
        : Results.NotFound());
app.MapGet("/api/groups/inventory-service", (KafkaReader kafka) =>
    FromKafka(() => Task.Run(() => kafka.GetGroupAsync("inventory-service", Topics.Orders))));
app.MapGet("/api/groups/order-service", (KafkaReader kafka) =>
    FromKafka(() => Task.Run(() => kafka.GetGroupAsync("order-service", Topics.Inventory))));

app.Run();

static async Task<IResult> FromKafka<T>(Func<Task<T>> read)
{
    try
    {
        return Results.Ok(await read());
    }
    catch (KafkaException)
    {
        return Results.Problem("Kafka did not answer.", statusCode: 503);
    }
}

static async Task<bool> IsHealthy(IHttpClientFactory clients, string service)
{
    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        using var response = await clients.CreateClient(service).GetAsync("/health", timeout.Token);
        return response.IsSuccessStatusCode;
    }
    catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
    {
        return false;
    }
}

static async Task<IResult> Forward(HttpRequest request, IHttpClientFactory clients, string service, string path)
{
    using var message = new HttpRequestMessage(new HttpMethod(request.Method), path);
    if (request.ContentLength > 0)
    {
        message.Content = new StringContent(await new StreamReader(request.Body).ReadToEndAsync(),
            System.Text.Encoding.UTF8, "application/json");
    }

    try
    {
        using var response = await clients.CreateClient(service).SendAsync(message);
        return Results.Content(await response.Content.ReadAsStringAsync(), "application/json",
            statusCode: (int)response.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
    {
        return Results.Problem($"{service} service is not running.", statusCode: 503);
    }
}
