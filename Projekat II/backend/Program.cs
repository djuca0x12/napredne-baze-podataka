
var builder = WebApplication.CreateBuilder(args);

// MongoDB konekcija
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();

    var connectionString =
        config.GetConnectionString("MongoDB")!;

    return new MongoClient(connectionString);
});

// MongoDB baza podataka
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var client = sp.GetRequiredService<IMongoClient>();

    var databaseName = config["MongoDB:Database"]!;

    return client.GetDatabase(databaseName);
});

// registracija servisa
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<ServicesService>();
builder.Services.AddScoped<PromoCodeService>();
builder.Services.AddScoped<FoodItemService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("CORS", policy =>
    {
        policy.AllowAnyHeader()
              .AllowAnyMethod()
              .WithOrigins(
                  "http://localhost:5173",
                  "https://localhost:5173",
                  "http://127.0.0.1:5173",
                  "https://127.0.0.1:5173"
              );
    });
});

// Dodato da bi se enumeracije konvertovale u string.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Swagger configuration
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

app.UseCors("CORS");

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.MapGet("/", async context =>
{
    context.Response.Redirect("/swagger");
    await Task.CompletedTask;
});

app.Run();