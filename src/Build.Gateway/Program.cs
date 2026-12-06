using Build.Gateway;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi("api");
builder.Services.AddHttpClient("Store", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["StoreUrl"] ?? "http://localhost:5001");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddHttpClient("Analyze", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["AnalyzeUrl"] ?? "http://localhost:5002");
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/api.json", "ВышBuild API"));
app.MapSubmissionEndpoints();

app.Run();
