using './main.bicep'

param env = 'dev'
param location = 'eastasia'
param appServiceLocation = 'malaysiawest'
param suffix = 'giida'
param costTier = 'always-free'
param appServiceSku = 'F1'
param useSqlFreeLimit = true
param enableSqlDeleteLock = true
param sqlAdminLogin = 'wordsoul_admin'
param entraAdminLogin = '2251052079nhanh@ou.edu.vn'
param entraAdminObjectId = '0a85e3e8-15ac-4414-b881-05fcabd2f012'
param superAdminUsername = 'admin_dev'
param superAdminEmail = 'admin-dev@wordsoul.local'
param enableSuperAdminBootstrap = true
param githubRepository = 'trvannhanh/vocamon-project'
param githubEnvironment = 'dev'

// Secret values are read from local environment variables at deployment time (never committed to Git).
param sqlAdminPassword = readEnvironmentVariable('WS_SQL_ADMIN_PASSWORD')
param jwtSigningKey = readEnvironmentVariable('WS_JWT_SIGNING_KEY')
param superAdminPassword = readEnvironmentVariable('WS_SUPERADMIN_PASSWORD')
