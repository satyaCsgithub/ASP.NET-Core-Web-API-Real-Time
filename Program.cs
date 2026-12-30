using OpenTelemetry.Resources;
using OpenTelemetry.Logs;
using OpenTelemetry.Trace;
using OpenTelemetry.Exporter;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Asp.Versioning;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NETWebAPI.Data;
using NETWebAPI.Filters;
using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using EmployeeWebAPI;

var builder = WebApplication.CreateBuilder(args);

// YARP Gateway
bool gatewayEnabled =
    builder.Configuration.GetValue<bool>("Gateway:Enabled");

if (gatewayEnabled)
{
    builder.Services
        .AddReverseProxy()
        .LoadFromConfig(
            builder.Configuration.GetSection("ReverseProxy"));
}
// YARP Gateway

// Add services to the container.

//builder.Services.AddControllers();

//Apply Content Negotiation

// builder.Services.AddControllers(options => 
// { 
//     options.RespectBrowserAcceptHeader = true;
// }).AddXmlSerializerFormatters();

// builder.Services.AddControllers(options => 
// { 
//     options.RespectBrowserAcceptHeader = true;
//     options.ReturnHttpNotAcceptable = true;
// }).AddXmlSerializerFormatters();

// builder.Services.AddControllers(options =>
// {
//     options.RespectBrowserAcceptHeader = true;
//     options.ReturnHttpNotAcceptable = true;
//     options.OutputFormatters.Add(new PlainTextOutputFormatter());
// })
// .AddXmlSerializerFormatters();

//Loki

// builder.Logging.AddOpenTelemetry(options =>
// {
//     options.SetResourceBuilder(
//         ResourceBuilder.CreateDefault()
//             .AddService("EmployeeWebAPI"));

//     options.IncludeFormattedMessage = true;
//     options.IncludeScopes = true;
//     options.ParseStateValues = true;

//     options.AddOtlpExporter();
// });

builder.Logging.AddOpenTelemetry(options =>
{
    options.SetResourceBuilder(
        ResourceBuilder.CreateDefault()
            .AddService("EmployeeWebAPI"));

    options.IncludeFormattedMessage = true;
    options.IncludeScopes = true;
    options.ParseStateValues = true;

    options.AddOtlpExporter(otlp =>
    {
        otlp.Endpoint = new Uri(
            builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]!);

        otlp.Protocol = OtlpExportProtocol.HttpProtobuf;

        otlp.Headers =
            builder.Configuration["OTEL_EXPORTER_OTLP_HEADERS"];
    });
});

//Loki

builder.Services.AddControllers(options =>
{
    options.RespectBrowserAcceptHeader = true;
    options.ReturnHttpNotAcceptable = true;
    options.OutputFormatters.Add(new PlainTextOutputFormatter());
    options.OutputFormatters.Add(new CsvOutputFormatter());
}).AddXmlSerializerFormatters();

//Apply Content Negotiation

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var xmlFilename =
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

    options.IncludeXmlComments(
        Path.Combine(AppContext.BaseDirectory, xmlFilename));

    // options.AddSecurityDefinition("BasicAuth",
    //     new OpenApiSecurityScheme
    //     {
    //         Type = SecuritySchemeType.Http,
    //         Scheme = "basic",
    //         In = ParameterLocation.Header,
    //         Description = "Enter Username and Password"
    //     });

    options.AddSecurityDefinition("Bearer",
    new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT token"
    });

    // options.AddSecurityRequirement(document =>
    //     new OpenApiSecurityRequirement
    //     {
    //         [new OpenApiSecuritySchemeReference(
    //             "BasicAuth",
    //             document)] = new List<string>()
    //     });

    options.AddSecurityRequirement(document =>
    new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(
            "Bearer",
            document)] = new List<string>()
    });

    // API VERSIONING
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "My API",
        Version = "v1"
    });

    options.SwaggerDoc("v2", new OpenApiInfo
    {
        Title = "My API",
        Version = "v2"
    });

    options.DocInclusionPredicate((docName, apiDesc) =>
    {
        return apiDesc.GroupName == docName;
    });
});
//Basic Authentication Swagger code is here

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    //,sqlOptions => sqlOptions.CommandTimeout(1)
    )
);

//Define a named policy
builder.Services.AddCors(Options =>
{
    Options.AddPolicy("AllowFrontEnd", policy =>
    {
        policy.WithOrigins("https://myapp.com", "http://localhost:5028")
              .WithMethods("GET", "POST", "PUT", "DELETE")
              .WithHeaders("Content-Type", "application/json");
    });
});

// builder.Services.AddCors(options =>{
//     options.AddPolicy("AllowFrontEnd", policy =>
//     {
//         policy.WithOrigins("http://localhost:5028")
//               .AllowAnyMethod()
//               .AllowAnyHeader();
//     });
// });

//Replace your current Basic Authentication registration with JWT
// builder.Services
// .AddAuthentication("BasicAuthentication")
// .AddScheme<AuthenticationSchemeOptions,
// BasicAuthenticationHandler>("BasicAuthentication", null);
// builder.Services.AddAuthorization();

//JWT Authentication

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer =
                    builder.Configuration["Jwt:Issuer"],

                ValidAudience =
                    builder.Configuration["Jwt:Audience"],

                IssuerSigningKey =
                    new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(
                            builder.Configuration["Jwt:Key"]!))
            };
    });

builder.Services.AddAuthorization();

//JWT Authentication

//Rate limit
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromSeconds(30);
        limiter.QueueLimit = 0;
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        context.HttpContext.Response.ContentType = "application/json";

        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                success = false,
                message = "You have exceeded the maximum limit of 5 requests within 30 seconds. Please try again after 30 seconds."
            },
            cancellationToken);
    };
});
//Rate limit

//Output Caching
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy("ApiCache", policy =>
    {
        policy.Expire(TimeSpan.FromSeconds(30));
    });
});
//Output Caching

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
//ApiVersion
builder.Services
    .AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;

        options.ApiVersionReader =
            new UrlSegmentApiVersionReader();
    })
    .AddMvc()
    .AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });
//ApiVersion

// Health Checks

// Health Checks
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

builder.Services
    .AddHealthChecks()
    .AddCheck(
        "api",
        () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(
            "API is running"),
        tags: new[] { "live" })
    .AddSqlServer(
        connectionString,
        tags: new[] { "ready" });

// Health Checks

// Register HybridCache
builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5),
        LocalCacheExpiration = TimeSpan.FromMinutes(2)
    };
});
// Register HybridCache

var httpTraceProcessor = new HttpTraceProcessor();

//OpenTelemetry Metrics

var meter = new Meter("EmployeeWebAPI.Metrics");

var requestCounter = meter.CreateCounter<long>(
    "http.server.request.count",
    unit: "requests");

var errorCounter = meter.CreateCounter<long>(
    "http.server.error.count",
    unit: "requests");

var requestDuration = meter.CreateHistogram<double>(
    "http.server.request.duration",
    unit: "ms");

//OpenTelemetry Metrics

//OpenTelemetry registration

// builder.Services.AddOpenTelemetry()
//     .ConfigureResource(resource =>
//         resource.AddService("EmployeeWebAPI"))
//     .WithTracing(tracing => tracing
//         .AddAspNetCoreInstrumentation(options =>
//         {
//             options.EnrichWithHttpRequest = (activity, request) =>
//             {
//                 activity.SetTag(
//                     "client.user_agent",
//                     request.Headers.UserAgent.ToString());

//                 activity.SetTag(
//                     "client.referer",
//                     request.Headers.Referer.ToString());
//             };

//             // Feature 2: Exception tracing
//             options.RecordException = true;

//             options.EnrichWithException = (activity, exception) =>
//             {
//                 activity.SetTag(
//                     "exception.type",
//                     exception.GetType().FullName);

//                 activity.SetTag(
//                     "exception.message",
//                     exception.Message);
//             };
//         })

//         //.AddProcessor(new HttpTraceProcessor())

//         .AddProcessor(httpTraceProcessor)

//         // Feature 3: SQL Server / EF Core tracing
//         .AddEntityFrameworkCoreInstrumentation(options =>
//         {
//             options.EnrichWithIDbCommand = (activity, command) =>
//             {
//                 activity.SetTag("db.statement", command.CommandText);
//             };
//         })

//         // Console exporter
//         .AddConsoleExporter()
//         .AddOtlpExporter()
//         )

//     //Metrics Monitoring
//     .WithMetrics(metrics =>
//     {
//         metrics
//             .AddMeter("EmployeeWebAPI.Metrics")
//             .AddConsoleExporter()
//             .AddOtlpExporter();
//     });


builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource =>
        resource.AddService("EmployeeWebAPI"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation(options =>
        {
            options.EnrichWithHttpRequest = (activity, request) =>
            {
                activity.SetTag(
                    "client.user_agent",
                    request.Headers.UserAgent.ToString());

                activity.SetTag(
                    "client.referer",
                    request.Headers.Referer.ToString());
            };

            // Exception tracing
            options.RecordException = true;

            options.EnrichWithException = (activity, exception) =>
            {
                activity.SetTag(
                    "exception.type",
                    exception.GetType().FullName);

                activity.SetTag(
                    "exception.message",
                    exception.Message);
            };
        })

        // Custom HTTP trace processor
        .AddProcessor(httpTraceProcessor)

        // Outgoing HTTP request tracing
        .AddHttpClientInstrumentation()

        // Custom ActivitySource
        .AddSource(EmployeeTracing.ActivitySource.Name)

        // SQL Server / EF Core tracing
        .AddEntityFrameworkCoreInstrumentation(options =>
        {
            options.EnrichWithIDbCommand = (activity, command) =>
            {
                activity.SetTag("db.statement", command.CommandText);
            };
        })

        // Console exporter
        .AddConsoleExporter()

        // Grafana Cloud Tempo exporter
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri(
                builder.Configuration[
                    "OTEL_EXPORTER_OTLP_ENDPOINT"]!.TrimEnd('/')
                + "/v1/traces");

            options.Protocol =
                OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;

            options.Headers =
                builder.Configuration[
                    "OTEL_EXPORTER_OTLP_HEADERS"];
        })
    )

    // Metrics Monitoring
    .WithMetrics(metrics =>
    {
        metrics
            .AddMeter("EmployeeWebAPI.Metrics")
            .AddConsoleExporter()
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri(
                    builder.Configuration[
                        "OTEL_EXPORTER_OTLP_ENDPOINT"]!.TrimEnd('/')
                    + "/v1/metrics");

                options.Protocol =
                    OpenTelemetry.Exporter.OtlpExportProtocol.HttpProtobuf;

                options.Headers =
                    builder.Configuration[
                        "OTEL_EXPORTER_OTLP_HEADERS"];
            });
    });

//OpenTelemetry registration

builder.Services.AddHealthChecks();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.UseSwagger();
    app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint(
        "/swagger/v1/swagger.json",
        "My API V1");

    c.SwaggerEndpoint(
        "/swagger/v2/swagger.json",
        "My API V2");
});
}

//HTTP Metrics Middleware

app.Use(async (context, next) =>
{
    var stopwatch = Stopwatch.StartNew();

    try
    {
        await next();
    }
    finally
    {
        stopwatch.Stop();

        int statusCode = context.Response.StatusCode;

        var tags = new TagList
        {
            { "http.request.method", context.Request.Method },
            { "http.response.status_code", statusCode }
        };

        // Total Request Count
        requestCounter.Add(1, tags);

        // Error Count (4xx and 5xx)
        if (statusCode >= 400)
        {
            errorCounter.Add(1, tags);
        }

        // Request Duration
        requestDuration.Record(
            stopwatch.Elapsed.TotalMilliseconds,
            tags);

        //Write metrics to the existing HTTP trace file
        httpTraceProcessor.WriteMetrics(
            context.Request.Method,
            statusCode,
            stopwatch.Elapsed.TotalMilliseconds);
    }
});

//HTTP Metrics Middleware

app.UseExceptionHandler();
app.UseHttpsRedirection();
//Must be placed before UseAuthorization
app.UseCors("AllowFrontEnd");
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();
//app.UseMiddleware<CustomCacheMiddleware>();

//API Health Check

// 1. API Liveness Check
app.MapGet("/health/live", () => Results.Ok(new
{
    status = "Healthy",
    message = "API is running"
}))
.WithName("HealthLive")
.WithTags("Health")
.AllowAnonymous();

// 2. Database Readiness Check
app.MapGet("/health/ready", async (
    HealthCheckService healthCheckService) =>
{
    var report = await healthCheckService.CheckHealthAsync(
        check => check.Tags.Contains("ready"));

    var statusCode = report.Status == HealthStatus.Healthy
        ? StatusCodes.Status200OK
        : StatusCodes.Status503ServiceUnavailable;

    return Results.Json(new
    {
        status = report.Status.ToString(),
        checks = report.Entries.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Status.ToString())
    }, statusCode: statusCode);
})
.WithName("HealthReady")
.WithTags("Health")
.AllowAnonymous();

// 3. Complete Health Check
app.MapGet("/health", async (
    HealthCheckService healthCheckService) =>
{
    var report = await healthCheckService.CheckHealthAsync();

    var statusCode = report.Status == HealthStatus.Healthy
        ? StatusCodes.Status200OK
        : StatusCodes.Status503ServiceUnavailable;

    return Results.Json(new
    {
        status = report.Status.ToString(),
        checks = report.Entries.ToDictionary(
            entry => entry.Key,
            entry => entry.Value.Status.ToString())
    }, statusCode: statusCode);
})
.WithName("Health")
.WithTags("Health")
.AllowAnonymous();

//API Health Check

//app.MapControllers();
//app.Run();

// if (gatewayEnabled)
// {
//     app.MapReverseProxy();
// }
// else
// {
//     app.MapControllers();
// }

if (gatewayEnabled)
{
    app.MapReverseProxy();
}
else
{
    app.MapHealthChecks("/health");
    app.MapControllers();
}

app.Run();