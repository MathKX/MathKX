// What MathKX runs on in Azure (ADR 0009; specs/007 research R15): the existing web app's settings, the key vault, and the
// database that profiles need: one on a PostgreSQL server that exists, or a new server in a private network. See README.md
// in this folder before deploying: it creates resources that cost money.
//
// The App Service plan is shared with other sites and is not managed here. Nor are the web app's custom domain, its
// certificate, and the identity GitHub deploys with; they are left as they are.
targetScope = 'resourceGroup'

@description('The region of everything here. Learner data stays in Norway (ADR 0009).')
@allowed(['norwayeast'])
param location string = 'norwayeast'

@description('The existing web app.')
param appName string

@description('The existing App Service plan the web app runs on, in this resource group. Its tier must offer Always On (research R9).')
param appServicePlanName string

@description('The existing Application Insights component the web app reports to.')
param appInsightsName string

@description('The existing Log Analytics workspace behind it.')
param logWorkspaceName string

@description('Whether the service gets the database, and the mail provider if there is one. While false, the service runs in guest mode (research R6).')
param profilesEnabled bool = false

@description('The host name of an existing PostgreSQL flexible server to use, with the database that existing-server.sql makes. The server is not managed here. Empty means that a new server is created, which costs money every month.')
param databaseHost string

@description('The password of the database user mathkx, letters and digits only. Needed the first time; leave it out later to keep the one that is in the vault.')
@secure()
param databasePassword string = ''

@description('The mail provider\'s secret key. Leave it out to keep the one that is in the vault.')
@secure()
param mailSecretKey string = ''

@description('The mail provider\'s project. Without it or the address below, profiles have no email (research R8).')
param mailProjectId string = ''

@description('The address messages are sent from, on a domain checked with the mail provider.')
param mailFromAddress string = ''

var suffix = uniqueString(resourceGroup().id)
var createServer = empty(databaseHost)
var databaseUser = 'mathkx'
var databaseName = 'mathkx'
var connectionSecretName = 'profiles-connection'
var mailSecretName = 'mail-secret-key'
var logDays = 30
var sendsMail = profilesEnabled && !empty(mailProjectId) && !empty(mailFromAddress)

// ---- For a new server only. The network: the server has no address on the internet, and the web app reaches it from its
// own subnet.

resource network 'Microsoft.Network/virtualNetworks@2024-05-01' = if (createServer) {
  name: 'mathkx-network'
  location: location
  properties: {
    addressSpace: { addressPrefixes: ['10.40.0.0/24'] }
    subnets: [
      {
        name: 'app'
        properties: {
          addressPrefix: '10.40.0.0/26'
          delegations: [{ name: 'app', properties: { serviceName: 'Microsoft.Web/serverFarms' } }]
        }
      }
      {
        name: 'database'
        properties: {
          addressPrefix: '10.40.0.64/28'
          delegations: [{ name: 'database', properties: { serviceName: 'Microsoft.DBforPostgreSQL/flexibleServers' } }]
        }
      }
    ]
  }

  resource appSubnet 'subnets' existing = { name: 'app' }
  resource databaseSubnet 'subnets' existing = { name: 'database' }
}

resource databaseZone 'Microsoft.Network/privateDnsZones@2024-06-01' = if (createServer) {
  name: 'mathkx.private.postgres.database.azure.com'
  location: 'global'

  resource link 'virtualNetworkLinks' = {
    name: 'mathkx-network'
    location: 'global'
    properties: {
      registrationEnabled: false
      virtualNetwork: { id: network.id }
    }
  }
}

// The server: the smallest burstable tier, 7 days of backups, and no copy in another region (research R9, R15).

resource database 'Microsoft.DBforPostgreSQL/flexibleServers@2024-08-01' = if (createServer) {
  name: 'mathkx-${suffix}'
  location: location
  sku: { name: 'Standard_B1ms', tier: 'Burstable' }
  properties: {
    version: '17'
    administratorLogin: databaseUser
    administratorLoginPassword: empty(databasePassword) ? null : databasePassword
    authConfig: { passwordAuth: 'Enabled', activeDirectoryAuth: 'Disabled' }
    storage: { storageSizeGB: 32 }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Disabled' }
    highAvailability: { mode: 'Disabled' }
    network: {
      delegatedSubnetResourceId: network::databaseSubnet.id
      privateDnsZoneArmResourceId: databaseZone.id
    }
  }
  dependsOn: [databaseZone::link]

  resource profiles 'databases' = {
    name: databaseName
    properties: { charset: 'UTF8', collation: 'en_US.utf8' }
  }
}

// ---- The vault: the connection string and the mail provider's key, read by the web app alone.

resource vault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: 'mathkx-${suffix}'
  location: location
  properties: {
    tenantId: tenant().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
    enableSoftDelete: true
  }
}

// The smallest tier has 35 connections for its users, and an existing server has other users. Npgsql would open up to 100.
// Two instances, as while a new one takes over, share them.
resource connectionSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(databasePassword)) {
  parent: vault
  name: connectionSecretName
  properties: {
    value: 'Host=${createServer ? database!.properties.fullyQualifiedDomainName : databaseHost};Port=5432;Database=${databaseName};Username=${databaseUser};Password=${databasePassword};SSL Mode=VerifyFull;Maximum Pool Size=15'
  }
}

resource mailSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = if (!empty(mailSecretKey)) {
  parent: vault
  name: mailSecretName
  properties: { value: mailSecretKey }
}

@description('Key Vault Secrets User: reads secrets, and nothing else.')
resource readSecrets 'Microsoft.Authorization/roleDefinitions@2022-04-01' existing = {
  scope: subscription()
  name: '4633458b-17de-408a-b874-0445c86b69e6'
}

resource appReadsSecrets 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: vault
  name: guid(vault.id, app.id, readSecrets.id)
  properties: {
    roleDefinitionId: readSecrets.id
    principalId: app.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

// ---- The web app.

resource plan 'Microsoft.Web/serverfarms@2024-04-01' existing = {
  name: appServicePlanName
}

resource app 'Microsoft.Web/sites@2024-04-01' = {
  name: appName
  location: location
  kind: 'app,linux'
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: plan.id
    httpsOnly: true
    clientAffinityEnabled: false
    virtualNetworkSubnetId: createServer ? network::appSubnet.id : null
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      alwaysOn: true // the hourly retention sweep runs only while the service does (research R9)
      minTlsVersion: '1.2'
      ftpsState: 'FtpsOnly'
    }
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: appInsightsName
}

// These are all the app's settings: one that is not here is removed at the next deployment.
resource settings 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: app
  name: 'appsettings'
  properties: union(
    {
      APPLICATIONINSIGHTS_CONNECTION_STRING: appInsights.properties.ConnectionString
      ApplicationInsightsAgent_EXTENSION_VERSION: '~3'
      XDT_MicrosoftApplicationInsights_Mode: 'Recommended'
    },
    profilesEnabled
      ? {
          ConnectionStrings__Profiles: '@Microsoft.KeyVault(VaultName=${vault.name};SecretName=${connectionSecretName})'
          // App Service ends TLS and forwards over http: without this, the anti-forgery cookie fails, and every client
          // shares one address in the throttling (research R5).
          Proxy__TrustForwardedHeaders: 'true'
        }
      : {},
    sendsMail
      ? {
          Mail__Scaleway__SecretKey: '@Microsoft.KeyVault(VaultName=${vault.name};SecretName=${mailSecretName})'
          Mail__Scaleway__ProjectId: mailProjectId
          Mail__Scaleway__FromAddress: mailFromAddress
        }
      : {}
  )
  dependsOn: [appReadsSecrets, connectionSecret, mailSecret, database::profiles]
}

// ---- Logs are kept 30 days (DL-042 (7)), as the privacy notice says.

// App Service's own request log is off, and would be kept as long if it were turned on.
resource requestLog 'Microsoft.Web/sites/config@2024-04-01' = {
  parent: app
  name: 'logs'
  properties: {
    httpLogs: { fileSystem: { enabled: false, retentionInDays: logDays, retentionInMb: 35 } }
  }
}

// Application Insights' tables keep 90 days of their own unless told otherwise, whatever the workspace says.
resource logWorkspace 'Microsoft.OperationalInsights/workspaces@2023-09-01' existing = {
  name: logWorkspaceName
}

resource logTables 'Microsoft.OperationalInsights/workspaces/tables@2022-10-01' = [
  for table in [
    'AppAvailabilityResults'
    'AppBrowserTimings'
    'AppDependencies'
    'AppEvents'
    'AppExceptions'
    'AppMetrics'
    'AppPageViews'
    'AppPerformanceCounters'
    'AppRequests'
    'AppSystemEvents'
    'AppTraces'
  ]: {
    parent: logWorkspace
    name: table
    properties: { retentionInDays: logDays, totalRetentionInDays: logDays }
  }
]

output vaultName string = vault.name
