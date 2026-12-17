// An installation's values. Copy this file to <name>.local.bicepparam, which git ignores, and fill it in (README.md).
using 'main.bicep'

param appName = 'my-web-app'
param appServicePlanName = 'my-plan'
param appInsightsName = 'my-insights'
param logWorkspaceName = 'my-workspace'

// An existing server's host name, or '' to create a server, which costs money every month.
param databaseHost = 'my-server.postgres.database.azure.com'

param profilesEnabled = false
// Both empty: profiles without email. Fill them in only when the mail provider's key is in the vault.
param mailProjectId = ''
param mailFromAddress = ''

// Never written here. Empty keeps what is in the vault.
param databasePassword = readEnvironmentVariable('MATHKX_DATABASE_PASSWORD', '')
param mailSecretKey = readEnvironmentVariable('MATHKX_MAIL_KEY', '')
