
using System.Text.Json;

using FluentValidation;

using ListingsApi.Endpoints;
using ListingsApi.Services;
using ListingsApi.Data;
using ListingsApi.Validators;

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Diagnostics;

// Создание приложения
var builder = WebApplication.CreateBuilder(args);

// OpenAPI и Swagger
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=listings.db"));

// Services
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<DistrictService>();

// FluentValidation
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Имена ошибок в JSON: title, price, rooms, districtId
ValidatorOptions.Global.PropertyNameResolver =
    (type, member, expression) =>
        member is null
            ? null
            : JsonNamingPolicy.CamelCase.ConvertName(member.Name);

// ProblemDetails
builder.Services.AddProblemDetails();

// CORS
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()));

// Создание приложения
var app = builder.Build();

// Обработка исключений
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = exception =>
        exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError
});

// Обработка пустых HTTP-ошибок: 400, 404 и других
app.UseStatusCodePages();

// Swagger
app.UseSwagger();
app.UseSwaggerUI();

// CORS
app.UseCors();

// OpenAPI
app.MapOpenApi();

// Endpoints
app.MapListingEndpoints();
app.MapDistrictEndpoints();

// Запуск
app.Run();
