# FileStorageApp

This application reads Azure credentials from environment variables at runtime. The Program.cs code expects the following environment variables to be set:

- AZURE_CLIENT_ID
- AZURE_TENANT_ID
- AZURE_CLIENT_SECRET

The code reads them like this:

var clientId = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");
var tenantId = Environment.GetEnvironmentVariable("AZURE_TENANT_ID");
var clientSecret = Environment.GetEnvironmentVariable("AZURE_CLIENT_SECRET");

How to set the variables for local development

- PowerShell (current session):
  $env:AZURE_CLIENT_ID = "<your-client-id>"
  $env:AZURE_TENANT_ID = "<your-tenant-id>"
  $env:AZURE_CLIENT_SECRET = "<your-client-secret>"

- PowerShell (persist for current user):
  setx AZURE_CLIENT_ID "<your-client-id>"
  setx AZURE_TENANT_ID "<your-tenant-id>"
  setx AZURE_CLIENT_SECRET "<your-client-secret>"
  Note: open a new terminal window after setx for the values to be available.

- Bash / macOS / Linux (current session):
  export AZURE_CLIENT_ID="<your-client-id>"
  export AZURE_TENANT_ID="<your-tenant-id>"
  export AZURE_CLIENT_SECRET="<your-client-secret>"

Deployments / Azure

- When running in Azure App Service or another hosted environment, set these values in the platform's Application Settings (Configuration) or use a managed identity instead of a client secret.

Security

- Do not commit secrets to source control. Use Azure Key Vault, user-secrets, or a managed identity for production scenarios.
