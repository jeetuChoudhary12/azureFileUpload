using System;
using Azure.Identity;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Core;

var builder = WebApplication.CreateBuilder(args);


// Add Azure Key Vault to configuration (will load secrets into IConfiguration)
// You can set the Key Vault URI in appsettings or use the hard-coded fallback below.
var keyVaultUri = builder.Configuration["KeyVaultUri"] ?? "https://jitenderkv.vault.azure.net/";
//builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());

// Read credentials from configuration (appsettings.json)
var clientId = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID"); 
var tenantId = Environment.GetEnvironmentVariable("AZURE_TENANT_ID"); 
var clientSecret = Environment.GetEnvironmentVariable("AZURE_CLIENT_SECRET"); 

// Validate configuration and fail fast with clear message
if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(clientSecret))
{
    throw new InvalidOperationException(
        "Azure AD client credentials are not configured. Set Azure:AZURE_CLIENT_ID, Azure:AZURE_TENANT_ID, and Azure:AZURE_CLIENT_SECRET in configuration.");
}

var cred = new ClientSecretCredential(tenantId, clientId, clientSecret);
builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), cred);


// Add services to the container.
builder.Services.AddControllers();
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
