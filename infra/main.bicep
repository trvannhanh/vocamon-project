targetScope = 'resourceGroup'

@description('Target environment name (dev or prod).')
@allowed([
  'dev'
  'prod'
])
param env string = 'dev'

@description('Primary Azure region for SQL Free Offer, Static Web Apps, and GitHub OIDC identity.')
param location string = 'eastasia'

@description('Azure region for App Service Plan & Web App (allows fallback when primary F1 stamp is full).')
param appServiceLocation string = 'malaysiawest'

@description('Short lowercase alphanumeric suffix for globally unique resource names.')
@minLength(3)
@maxLength(12)
param suffix string

@description('Cost tier tag value for governance reporting.')
param costTier string = 'always-free'

@description('App Service Plan SKU (F1 for Always Free dev, B1+ for prod).')
param appServiceSku string = 'F1'

@description('Enable Azure SQL Database Free Offer with hard AutoPause exhaustion ($0).')
param useSqlFreeLimit bool = true

@description('Attach CanNotDelete resource lock on Azure SQL Server.')
param enableSqlDeleteLock bool = true

@description('Azure SQL Server SQL administrator login.')
param sqlAdminLogin string = 'wordsoul_admin'

@description('Azure SQL Server SQL administrator password.')
@secure()
@minLength(12)
param sqlAdminPassword string

@description('Microsoft Entra ID administrator UPN for Azure SQL Server.')
param entraAdminLogin string

@description('Microsoft Entra ID administrator Object ID for Azure SQL Server.')
param entraAdminObjectId string

@description('JWT signing key (>= 64 chars recommended).')
@secure()
@minLength(32)
param jwtSigningKey string

@description('Initial SuperAdmin username bootstrapped on clean database.')
param superAdminUsername string = 'admin_dev'

@description('Initial SuperAdmin email bootstrapped on clean database.')
param superAdminEmail string = 'admin-dev@wordsoul.local'

@description('Initial SuperAdmin password (>= 8 chars).')
@secure()
@minLength(8)
param superAdminPassword string

@description('Enable clean-deploy SuperAdmin bootstrap (set to false after first login).')
param enableSuperAdminBootstrap bool = true

@description('GitHub repository in owner/repo format for OIDC Federated Credentials.')
param githubRepository string = 'trvannhanh/vocamon-project'

@description('GitHub Actions Environment name allowed to deploy to this Azure environment.')
param githubEnvironment string = env

var commonTags = {
  project: 'wordsoul'
  env: env
  'cost-tier': costTier
  'managed-by': 'bicep'
}

var sqlServerName = 'wordsoul-sql-${env}-${suffix}'
var sqlDatabaseName = 'wordsoul-db-${env}'
var appServicePlanName = 'asp-wordsoul-${env}'
var webAppName = 'wordsoul-api-${env}-${suffix}'
var swaAppName = 'wordsoul-app-${env}'
var swaAdminName = 'wordsoul-admin-${env}'
var githubIdentityName = 'id-wordsoul-github-${env}'

// Built-in Azure RBAC role: Website Contributor
var websiteContributorRoleId = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  'de139f84-1756-47ae-9be6-808fbbe84772'
)

var aspNetCoreEnvironment = env == 'dev' ? 'Staging' : 'Production'

// 1. Azure SQL Server (supports both Entra ID Auth & SQL Auth, TLS 1.2+)
resource sqlServer 'Microsoft.Sql/servers@2023-08-01-preview' = {
  name: sqlServerName
  location: location
  tags: commonTags
  properties: {
    administratorLogin: sqlAdminLogin
    administratorLoginPassword: sqlAdminPassword
    version: '12.0'
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'User'
      login: entraAdminLogin
      sid: entraAdminObjectId
      tenantId: tenant().tenantId
      azureADOnlyAuthentication: false
    }
  }
}

// Allow Azure services (required for App Service F1 to reach Azure SQL)
resource sqlAllowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01-preview' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// 2. Azure SQL Database — Serverless Gen5 (Free Offer + AutoPause hard-stop for dev)
resource sqlDatabase 'Microsoft.Sql/servers/databases@2023-08-01-preview' = {
  parent: sqlServer
  name: sqlDatabaseName
  location: location
  tags: commonTags
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 2
  }
  properties: {
    autoPauseDelay: useSqlFreeLimit ? null : 15
    minCapacity: useSqlFreeLimit ? null : json('0.5')
    requestedBackupStorageRedundancy: 'Local'
    useFreeLimit: useSqlFreeLimit
    freeLimitExhaustionBehavior: useSqlFreeLimit ? 'AutoPause' : null
  }
}

// 3. CanNotDelete Resource Lock on SQL Server (prevents accidental deletion)
resource sqlServerLock 'Microsoft.Authorization/locks@2020-05-01' = if (enableSqlDeleteLock) {
  name: 'lock-sql-${env}-nodelete'
  scope: sqlServer
  properties: {
    level: 'CanNotDelete'
    notes: 'Protect WordSoul SQL Server and Database from accidental deletion.'
  }
}

// 4. Static Web Apps (Free) — created before Web App so AllowedOrigins wires automatically
resource swaApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: swaAppName
  location: location
  tags: commonTags
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {}
}

resource swaAdmin 'Microsoft.Web/staticSites@2023-12-01' = {
  name: swaAdminName
  location: location
  tags: commonTags
  sku: {
    name: 'Free'
    tier: 'Free'
  }
  properties: {}
}

// 5. App Service Plan (Linux F1 Always Free for dev)
resource appServicePlan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: appServicePlanName
  location: appServiceLocation
  tags: commonTags
  kind: 'linux'
  sku: {
    name: appServiceSku
  }
  properties: {
    reserved: true
  }
}

var swaAppUrl = 'https://${swaApp.properties.defaultHostname}'
var swaAdminUrl = 'https://${swaAdmin.properties.defaultHostname}'
var sqlConnectionString = 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Initial Catalog=${sqlDatabaseName};Persist Security Info=False;User ID=${sqlAdminLogin};Password=${sqlAdminPassword};MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60;'

// 6. Backend API Web App (.NET 10, System-Assigned Managed Identity, HTTPS Only, SignalR Affinity)
resource webApp 'Microsoft.Web/sites@2023-12-01' = {
  name: webAppName
  location: appServiceLocation
  tags: commonTags
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: appServicePlan.id
    httpsOnly: true
    clientAffinityEnabled: true
    siteConfig: {
      linuxFxVersion: 'DOTNETCORE|10.0'
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      http20Enabled: true
      alwaysOn: appServiceSku != 'F1'
      appSettings: [
        {
          name: 'ASPNETCORE_ENVIRONMENT'
          value: aspNetCoreEnvironment
        }
        {
          name: 'Database__Provider'
          value: 'SqlServer'
        }
        {
          name: 'ConnectionStrings__DefaultConnection'
          value: sqlConnectionString
        }
        {
          name: 'AllowedOrigins'
          value: '${swaAppUrl},${swaAdminUrl}'
        }
        {
          name: 'AppSettings__Token'
          value: jwtSigningKey
        }
        {
          name: 'AppSettings__Issuer'
          value: 'WordSoulApi'
        }
        {
          name: 'AppSettings__Audience'
          value: 'WordSoulApiAudience'
        }
        {
          name: 'AppSettings__WebAppUrl'
          value: swaAppUrl
        }
        {
          name: 'Bootstrap__SuperAdmin__Enabled'
          value: string(enableSuperAdminBootstrap)
        }
        {
          name: 'Bootstrap__SuperAdmin__Username'
          value: superAdminUsername
        }
        {
          name: 'Bootstrap__SuperAdmin__Email'
          value: superAdminEmail
        }
        {
          name: 'Bootstrap__SuperAdmin__Password'
          value: superAdminPassword
        }
        {
          name: 'Pronunciation__UseLiveProvider'
          value: 'false'
        }
        {
          name: 'Features__ExternalProviders__TtsLiveEnabled'
          value: 'false'
        }
        {
          name: 'Features__ExternalProviders__AiVocabularyLiveEnabled'
          value: 'false'
        }
        {
          name: 'Features__ExternalProviders__ImageSearchLiveEnabled'
          value: 'false'
        }
        {
          name: 'Features__ReleaseGates__C0T002Satisfied'
          value: 'false'
        }
      ]
    }
  }
  dependsOn: [
    sqlDatabase
  ]
}

// 7. User-Assigned Managed Identity + Federated Credential for GitHub Actions OIDC
// Works inside school Entra ID tenants without requiring tenant App Registration permissions.
resource githubIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: githubIdentityName
  location: location
  tags: commonTags
}

resource githubFederatedCredential 'Microsoft.ManagedIdentity/userAssignedIdentities/federatedIdentityCredentials@2023-01-31' = {
  parent: githubIdentity
  name: 'github-actions-${githubEnvironment}'
  properties: {
    issuer: 'https://token.actions.githubusercontent.com'
    subject: 'repo:${githubRepository}:environment:${githubEnvironment}'
    audiences: [
      'api://AzureADTokenExchange'
    ]
  }
}

// 8. Least-Privilege RBAC: grant Website Contributor ONLY on this Web App
resource githubWebAppDeployRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(webApp.id, githubIdentity.id, websiteContributorRoleId)
  scope: webApp
  properties: {
    roleDefinitionId: websiteContributorRoleId
    principalId: githubIdentity.properties.principalId
    principalType: 'ServicePrincipal'
  }
}

output apiUrl string = 'https://${webApp.properties.defaultHostName}'
output apiName string = webApp.name
output swaAppUrl string = swaAppUrl
output swaAppName string = swaApp.name
output swaAdminUrl string = swaAdminUrl
output swaAdminName string = swaAdmin.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output sqlDatabaseName string = sqlDatabase.name
output webAppManagedIdentityPrincipalId string = webApp.identity.principalId
output githubOidcClientId string = githubIdentity.properties.clientId
output tenantId string = tenant().tenantId
output subscriptionId string = subscription().subscriptionId
