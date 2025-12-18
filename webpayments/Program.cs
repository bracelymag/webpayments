using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using webpayments.Payments;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

// setup paypal client
builder.Services.AddSingleton(_ => new PaypalClient(
    builder.Configuration["PaypalSettings:ClientId"]!,
    builder.Configuration["PaypalSettings:ClientSecret"]!,
    builder.Configuration["PaypalSettings:BaseUrl"]!
));

// setup pesepay and paynow
builder.Services.AddHttpClient<PesepayPaymentService>();
builder.Services.AddHttpClient<PaynowService>();
builder.Services.AddScoped<PaynowService>();

// setup openapi
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        document.Components ??= new();
        
        document.Components.SecuritySchemes["BearerAuth"] = new Microsoft.OpenApi.Models.OpenApiSecurityScheme
        {
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "JWT Authorization header using the Bearer scheme."
        };

        // Apply globally
        document.SecurityRequirements.Add(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.Models.OpenApiSecurityScheme
                {
                    Reference = new Microsoft.OpenApi.Models.OpenApiReference
                    {
                        Id = "BearerAuth",
                        Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme
                    }
                },
                Array.Empty<string>()
            }
        });

        return Task.CompletedTask;
    });
});

// setup cross origin policy
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("AllowOrigin", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// session configuration
builder.Services.AddDistributedMemoryCache();
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.Http2.KeepAlivePingDelay = TimeSpan.FromSeconds(90);
    serverOptions.Limits.Http2.KeepAlivePingTimeout = TimeSpan.FromMinutes(3);
});

// configure jwt authentication

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.SaveToken = true;
        options.RequireHttpsMetadata = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });

builder.Services.AddAuthorization();

// compressing requests
builder.Services.AddResponseCompression(opt =>
{
    opt.EnableForHttps = true;
    opt.MimeTypes = new[] { "application/json", "text/plain" };
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseResponseCompression();

// add security headers for proxing using nginx
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});
app.UseStatusCodePages();
app.UseRouting();
app.UseCors("AllowOrigin");
app.UseAuthentication();
app.UseAuthorization();

// map controllers
app.MapControllers();

app.MapControllerRoute(
    "areas",
    "{area:exists}/{controller}/{action}/{id?}");

// map openapi and scalar
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options
        .WithTitle("WEB PAYMENTS API") // Set title
        .WithTheme(ScalarTheme.Moon) // Theme
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient); // Default client
});

foreach (var desc in app.Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>().ApiDescriptionGroups
             .Items)
{
    Console.WriteLine($"[Scalar] Found {desc.Items.Count} endpoints in group '{desc.GroupName}'");
    foreach (var item in desc.Items)
        Console.WriteLine($"   {item.HttpMethod} {item.RelativePath}");
}

app.Run();