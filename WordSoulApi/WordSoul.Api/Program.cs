using CloudinaryDotNet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using StackExchange.Redis;
using System.Text;
using System.Reflection;
using FirebaseAdmin;
using WordSoul.Api;
using Google.Apis.Auth.OAuth2;
using WordSoul.Api.Errors;
using WordSoul.Api.Extensions;
using WordSoul.Api.Hubs;
using WordSoul.Api.Routing;
using WordSoul.Api.Services;
using WordSoul.Application.Common;
using WordSoul.Application.Configuration;
using WordSoul.Application.Interfaces;
using WordSoul.Application.Interfaces.Repositories;
using WordSoul.Application.Interfaces.Services;
using WordSoul.Application.Policies;
using WordSoul.Application.Learning.QuestionFlow;
using WordSoul.Application.Learning.InitialRecall;
using WordSoul.Application.Services;
using WordSoul.Application.Learning.ReviewOutcome;
using WordSoul.Application.Services.SRS;
using WordSoul.Infrastructure.BackgroundServices;
using WordSoul.Infrastructure.Common;
using WordSoul.Infrastructure.ExternalServices;
using WordSoul.Infrastructure.Persistence;
using WordSoul.Infrastructure.Persistence.Repositories;
using WordSoul.Infrastructure.RateLimiting;
using WordSoul.Infrastructure.Services;
using WordSoul.Api.Middlewares;
using WordSoul.Api.Options;


var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("Appsettings/appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile($"Appsettings/appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true)
    .AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true)
    .AddEnvironmentVariables();

var providerReleaseGateSatisfied = builder.Configuration.GetValue<bool>(
    "Features:ReleaseGates:C0T002Satisfied");
var pronunciationLiveEnabled = builder.Configuration.GetValue<bool>(
    "Pronunciation:UseLiveProvider");
var aiVocabularyLiveEnabled = builder.Configuration.GetValue<bool>(
    "Features:ExternalProviders:AiVocabularyLiveEnabled");
var aiLanguageCoachLiveEnabled = builder.Configuration.GetValue<bool>(
    "Features:ExternalProviders:AiLanguageCoachLiveEnabled");
var aiMediaLiveEnabled = builder.Configuration.GetValue<bool>(
    "Features:ExternalProviders:AiMediaLiveEnabled");
var imageSearchLiveEnabled = builder.Configuration.GetValue<bool>(
    "Features:ExternalProviders:ImageSearchLiveEnabled");
var ttsLiveEnabled = builder.Configuration.GetValue<bool>(
    "Features:ExternalProviders:TtsLiveEnabled");

builder.Services.Configure<PronunciationOptions>(
    builder.Configuration.GetSection(PronunciationOptions.SectionName));
builder.Services.Configure<SpeechDegradationOptions>(
    builder.Configuration.GetSection(SpeechDegradationOptions.SectionName));
builder.Services.Configure<GeminiOptions>(
    builder.Configuration.GetSection(GeminiOptions.SectionName));
builder.Services.Configure<UserBudgetOptions>(
    builder.Configuration.GetSection(UserBudgetOptions.SectionName));

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
// builder.Services.AddOpenApi();

// HttpClient factory (dùng cho Google OAuth và các external HTTP calls)
builder.Services.AddHttpClient();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "WordSoul API";
        document.Info.Version = "v1";
        document.Info.Description = "Hệ thống API hỗ trợ học từ vựng và quản lý thú ảo.";

        // Cấu hình bảo mật
        var scheme = new Microsoft.OpenApi.OpenApiSecurityScheme
        {
            Type = Microsoft.OpenApi.SecuritySchemeType.Http,
            Name = "Authorization",
            In = Microsoft.OpenApi.ParameterLocation.Header,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            Description = "Nhập Token JWT (chỉ phần chuỗi, không bao gồm 'Bearer ')."
        };

        document.Components ??= new Microsoft.OpenApi.OpenApiComponents();
        document.Components.SecuritySchemes.Add("Bearer", scheme);

        // Áp dụng Security Requirement cho tất cả các endpoint (Yêu cầu ổ khóa xuất hiện)
        document.Security ??= new List<Microsoft.OpenApi.OpenApiSecurityRequirement>();
        document.Security.Add(new Microsoft.OpenApi.OpenApiSecurityRequirement
        {
            {
                new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", document), []
            }
        });

        return Task.CompletedTask;
    });
});

// Cấu hình Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
        .WriteTo.Console()
        .WriteTo.File(
            path: "logs/log-.txt",
            rollingInterval: RollingInterval.Day,
            outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}");
});

var dbProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
builder.Services.AddDbContext<WordSoulDbContext>(options =>
{
    if (string.Equals(dbProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"),
            b => b.MigrationsAssembly("WordSoul.Infrastructure"));
    }
    else if (string.Equals(dbProvider, "PostgreSql", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(dbProvider, "PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(dbProvider, "Npgsql", StringComparison.OrdinalIgnoreCase))
    {
        var runtimeConnStr = builder.Configuration.GetConnectionString("PostgreSqlPooler")
            ?? builder.Configuration.GetConnectionString("PostgreSqlConnection")
            ?? builder.Configuration.GetConnectionString("DefaultConnection");

        options.UseNpgsql(runtimeConnStr, b =>
        {
            b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql");
            b.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null);
        });
    }
    else
    {
        throw new InvalidOperationException(
            $"Unsupported database provider: '{dbProvider}'. Valid providers are 'SqlServer' and 'PostgreSql'.");
    }
});

// Thêm dịch vụ CORS
var allowedOrigins = builder.Configuration["AllowedOrigins"]?
    .Split(",", StringSplitOptions.RemoveEmptyEntries)
    ?? ["http://localhost:5173", "http://localhost:3000"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .WithExposedHeaders("X-Reward-Config-Version", "ETag")
              .AllowCredentials();
    });
});


builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["AppSettings:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["AppSettings:Audience"],
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["AppSettings:Token"]!)),
            ValidateIssuerSigningKey = true
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) &&
                    (path.StartsWithSegments(ApiRoutes.NotificationHub) ||
                     path.StartsWithSegments(ApiRoutes.BattleHub) ||
                     path.StartsWithSegments(ApiRoutes.AiContentCollaborationHub)))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(PronunciationHistoryAccessPolicy.PolicyName, policy =>
        policy.RequireAuthenticatedUser().RequireClaim(
            PronunciationHistoryAccessPolicy.PermissionClaimType,
            PronunciationHistoryAccessPolicy.Permission));
});

// Thêm dịch vụ SignalR
builder.Services.AddSignalR(options =>
{
    // Tùy chọn debug trong môi trường phát triển
    if (builder.Environment.IsDevelopment())
    {
        options.EnableDetailedErrors = true;
    }
});

// Problem Details (RFC 7807) + Global Exception Handling
builder.Services.AddWordSoulProblemDetails();

// Add in-memory caching service
builder.Services.AddMemoryCache();
builder.Services.AddLogging();

// Add Redis cache (IDistributedCache) — fallback to In-Memory when Redis:ConnectionString is empty
var rawRedisConn = builder.Configuration["Redis:ConnectionString"];
var hasRedisConnection = !string.IsNullOrWhiteSpace(rawRedisConn);
var redisConn = hasRedisConnection ? rawRedisConn! : "localhost:6379";
var redisConfig = ConfigurationOptions.Parse(redisConn);
redisConfig.AbortOnConnectFail = false;
redisConfig.ConnectTimeout = 5000;
redisConfig.DefaultDatabase = builder.Configuration.GetValue<int?>("Redis:AiSemanticCacheDatabase") ?? 3;

if (hasRedisConnection)
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.ConfigurationOptions = redisConfig;
        options.InstanceName = "wordsoul:";
    });
}
else
{
    builder.Services.AddDistributedMemoryCache();
}

// Register IConnectionMultiplexer (shared Redis connection) for RedisRateLimiter.
// Reuses the same connection configuration — no duplicate connection options.
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConfig));

if ((pronunciationLiveEnabled || ttsLiveEnabled) && providerReleaseGateSatisfied)
{
    builder.Services.AddSingleton<ISpeechMonthlyBudgetStore, RedisSpeechMonthlyBudgetStore>();
    builder.Services.AddSingleton<ISpeechProviderGuard, SpeechProviderGuard>();
}
else
{
    builder.Services.AddSingleton<ISpeechProviderGuard, NoOpSpeechProviderGuard>();
}

// Register Redis-backed distributed rate limiter for cost-sensitive policies
// (ai-vocabulary, audio-generation). Registered as Singleton — stateless, thread-safe.
builder.Services.AddSingleton<RedisRateLimiter>();

// Register Redis Cache Service
builder.Services.AddSingleton<IVocabularyAiCacheService, VocabularyAiCacheService>();

// Register DB Transaction Lock Provider
builder.Services.AddSingleton<IDbTransactionLockProvider, DbTransactionLockProvider>();

// Register repository and service (giữ nguyên như code bạn gửi)
builder.Services.AddScoped<IVocabularyRepository, VocabularyRepository>();
builder.Services.AddScoped<IVocabularyService, VocabularyService>();
builder.Services.AddScoped<IVocabularyLifecycleService, VocabularyLifecycleService>();
builder.Services.AddScoped<IVocabularyAssetReplacementService, VocabularyAssetReplacementService>();
builder.Services.AddScoped<IAuthRepository, AuthRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddScoped<IPetRepository, PetRepository>();
builder.Services.AddScoped<IVocabularySetService, VocabularySetService>();
builder.Services.AddScoped<IVocabularySetRepository, VocabularySetRepository>();
builder.Services.AddScoped<ILearningSessionService, LearningSessionService>();
builder.Services.AddScoped<ILearningSessionRepository, LearningSessionRepository>();
builder.Services.AddScoped<IAnswerRecordRepository, AnswerRecordRepository>();
builder.Services.AddScoped<IUserVocabularyProgressRepository, UserVocabularyProgressRepository>();
builder.Services.AddScoped<IUserVocabularyProgressService, UserVocabularyProgressService>();
builder.Services.AddScoped<ISetRewardPetRepository, SetRewardPetRepository>();
builder.Services.AddScoped<ISetRewardPetService, SetRewardPetService>();
builder.Services.AddScoped<ISetRewardConfigurationMutationService, SetRewardConfigurationMutationService>();
builder.Services.AddScoped<IContentDecisionAppealService, ContentDecisionAppealService>();
builder.Services.AddScoped<IUserOwnedPetRepository, UserOwnedPetRepository>();
builder.Services.AddScoped<IUserOwnedPetService, UserOwnedPetService>();
builder.Services.AddScoped<IUserVocabularySetRepository, UserVocabularySetRepository>();
builder.Services.AddScoped<IUserVocabularySetService, UserVocabularySetService>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
builder.Services.AddScoped<ISetVocabularyRepository, SetVocabularyRepository>();
builder.Services.AddScoped<ISetVocabularyService, SetVocabularyService>();
builder.Services.AddScoped<ISessionVocabularyRepository, SessionVocabularyRepository>();
builder.Services.AddScoped<IItemRepository, ItemRepository>();
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<IAchievementRepository, AchievementRepository>();
builder.Services.AddScoped<IAchievementService, AchievementService>();
builder.Services.AddScoped<IUserAchievementRepository, UserAchievementRepository>();
builder.Services.AddScoped<IUserAchievementService, UserAchievementService>();

builder.Services.AddScoped<IPetBuffService, PetBuffService>();
builder.Services.AddScoped<IPetEffectCatalogService, PetEffectCatalogService>();
builder.Services.AddScoped<ICombatRulesetCatalogService, CombatRulesetCatalogService>();
builder.Services.AddScoped<IPetCollectionMetricsService, PetCollectionMetricsService>();
builder.Services.AddScoped<ISystemConfigurationService, SystemConfigurationService>();
builder.Services.AddScoped<
    ISrsAlgorithmSettingsProvider,
    SrsAlgorithmSettingsProvider>();
builder.Services.AddScoped<IEmailService, SendGridEmailService>();
builder.Services.AddScoped<IFcmService, FcmService>();

// Upload Assests
builder.Services.AddSingleton<IImageBackgroundRemovalService, ImageSharpBackgroundRemovalService>();
builder.Services.AddScoped<IUploadAssetsService, UploadAssetsService>();

// SRS
builder.Services.AddScoped<ISRSService, SRSService>();
builder.Services.AddScoped<IPronunciationPracticeService, PronunciationPracticeService>();
builder.Services.AddScoped<IPronunciationHistoryAccessService, PronunciationHistoryAccessService>();
builder.Services.AddScoped<IPronunciationSkillProfileService, PronunciationSkillProfileService>();
builder.Services.AddScoped<IPronunciationSkillMessageConsumer, PronunciationSkillMessageConsumer>();
builder.Services.AddSingleton<IPronunciationMemoryImpactPolicy, PronunciationMemoryImpactPolicy>();
builder.Services.AddSingleton<ReviewQueueHandoffPolicy>();
builder.Services.AddSingleton<ReviewScheduleSignalPolicy>();
builder.Services.AddSingleton<SrsPolicyRecoveryPolicy>();
builder.Services.AddSingleton<SrsSpeakingChannelGuardPolicy>();
builder.Services.AddSingleton<PetEffortCompensationPolicy>();
builder.Services.AddScoped<IVocabularyReviewHistoryRepository, VocabularyReviewHistoryRepository>();

//Background Service
builder.Services.AddHostedService<NotificationBackgroundService>();
builder.Services.AddHostedService<EmailReminderBackgroundService>();
builder.Services.AddHostedService<SmartTimingAnalyzerWorker>();
builder.Services.AddHostedService<AiStagingCleanupWorker>();

// System Logs
builder.Services.AddSingleton<SystemLogQueue>();
builder.Services.AddHostedService<SystemLogBackgroundWorker>();
builder.Services.AddHostedService<LogCleanupBackgroundWorker>();

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IRealtimeNotificationService, SignalRNotificationService>();

// Register SRSAlgorithm & FSRS Shadow calculator
builder.Services.AddScoped<SRSAlgorithm>();
builder.Services.AddScoped<FsrsAlgorithm>();

builder.Services.AddSingleton<LegacyQuestionFlowPolicy>();
builder.Services.AddSingleton<LearningQuestionFlowPolicy>();
builder.Services.AddSingleton<ReviewQuestionFlowPolicy>();
builder.Services.AddSingleton<ReviewV6FlowPolicy>();
builder.Services.AddSingleton<ReviewModalitySelector>();
builder.Services.AddSingleton<AdaptiveLearningFlowPolicy>();
builder.Services.AddSingleton<AdaptiveSpeakingLearningFlowPolicy>();
builder.Services.AddSingleton<AdaptiveLearningV5FlowPolicy>();
builder.Services.AddSingleton<IQuestionFlowResolver, QuestionFlowResolver>();
builder.Services.AddSingleton<IInitialRecallGradingPolicy, InitialRecallGradingPolicy>();
builder.Services.AddScoped<IInitialRecallRecorder, InitialRecallRecorder>();
builder.Services.AddScoped<IReviewOutcomeProcessor, ReviewOutcomeProcessor>();

builder.Services.AddScoped<ITimeProvider, SystemTimeProvider>();
builder.Services.AddScoped<IDailyQuestService, DailyQuestService>();
builder.Services.AddScoped<SetMutationDeliveryService>();
builder.Services.AddScoped<ISetMutationStateService, SetMutationStateService>();
builder.Services.AddHostedService<SetMutationWorker>();
builder.Services.AddScoped<LearningSessionCompletionDeliveryService>();
builder.Services.AddHostedService<LearningSessionCompletionWorker>();
builder.Services.AddScoped<IUserInventoryService, UserInventoryService>();

// Pronunciation Practice
builder.Services.AddGatedPronunciationProvider(
    builder.Environment.EnvironmentName, pronunciationLiveEnabled, providerReleaseGateSatisfied);
builder.Services.AddScoped<IPronunciationAttemptRepository, PronunciationAttemptRepository>();
builder.Services.AddScoped<IVoiceConsentRepository, VoiceConsentRepository>();
builder.Services.AddScoped<IPronunciationSkillProfileRepository, PronunciationSkillProfileRepository>();
builder.Services.AddSingleton<IPronunciationOperationRegistry, PronunciationOperationRegistry>();
builder.Services.AddSingleton<IPronunciationOperationalMetrics, PronunciationOperationalMetrics>();

// Gym Leader Progression
builder.Services.AddScoped<IGymLeaderService, GymLeaderService>();
builder.Services.AddScoped<IRoomUnlockEvaluator, RoomUnlockEvaluator>();
builder.Services.AddScoped<IRoomUnlockService, RoomUnlockService>();
builder.Services.Configure<BattleFeatureOptions>(
    builder.Configuration.GetSection(BattleFeatureOptions.SectionName));
builder.Services.Configure<AiMetricsOptions>(
    builder.Configuration.GetSection(AiMetricsOptions.SectionName));
builder.Services.AddScoped<IPetCombatAssetVerifier, PetCombatAssetVerifier>();
builder.Services.AddScoped<IBattleQuestionSetProvider, BattleQuestionSetProvider>();
builder.Services.AddScoped<ArenaBattleService>();
builder.Services.AddScoped<IArenaBattleService>(sp => sp.GetRequiredService<ArenaBattleService>());
builder.Services.AddScoped<IPveMatchService>(sp => sp.GetRequiredService<ArenaBattleService>());
builder.Services.AddScoped<IPvpMatchService>(sp => sp.GetRequiredService<ArenaBattleService>());
builder.Services.AddScoped<IMatchHistoryService>(sp => sp.GetRequiredService<ArenaBattleService>());
builder.Services.AddScoped<IMatchExpirationService, MatchExpirationService>();
builder.Services.AddHostedService<MatchExpirationWorker>();

// User Groups
builder.Services.AddScoped<IUserGroupService, UserGroupService>();

// Clean Deploy Bootstrap & Readiness
builder.Services.AddScoped<ICleanDeployBootstrapService, CleanDeployBootstrapService>();

// Admin Dashboard
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

// PvP Matchmaking – Singleton vì queue phải dùng chung giữa requests
builder.Services.AddSingleton<IMatchmakingQueueService, MatchmakingQueueService>();
builder.Services.AddSingleton<IMatchmakingNotifier, MatchmakingNotifier>();
builder.Services.AddHostedService<MatchmakingWorker>();

// Configure Cloudinary (fallback placeholder avoids breaking read/bulk-import endpoints on clean deploys without Cloudinary keys)
builder.Services.AddSingleton<Cloudinary>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var cloudinarySettings = configuration.GetSection("Cloudinary");
    var cloudName = cloudinarySettings["CloudName"];
    var apiKey = cloudinarySettings["ApiKey"];
    var apiSecret = cloudinarySettings["ApiSecret"];

    if (string.IsNullOrWhiteSpace(cloudName) ||
        string.IsNullOrWhiteSpace(apiKey) ||
        string.IsNullOrWhiteSpace(apiSecret))
    {
        Log.Warning("Cloudinary settings are not configured. Image uploads will fail until Cloudinary__CloudName, Cloudinary__ApiKey, and Cloudinary__ApiSecret are set.");
        return new Cloudinary(new Account("unconfigured", "unconfigured", "unconfigured"));
    }

    var account = new Account(cloudName, apiKey, apiSecret);
    return new Cloudinary(account);
});

// Configure Firebase Admin
var firebaseJson = builder.Configuration["Firebase:ServiceAccountJson"];

if (!string.IsNullOrEmpty(firebaseJson))
{
    // Đọc từ biến môi trường (Azure App Service)
    FirebaseApp.Create(new AppOptions()
    {
        Credential = GoogleCredential.FromJson(firebaseJson)
    });
    Log.Information("Firebase Admin initialized from Environment Variables.");
}
else
{
    // Fallback đọc từ file cục bộ (Local Development)
    var firebaseKeyPath = Path.Combine(builder.Environment.ContentRootPath, "Appsettings/vocamon-7932b-firebase-adminsdk-fbsvc-a967a14219.json");
    if (File.Exists(firebaseKeyPath))
    {
        FirebaseApp.Create(new AppOptions()
        {
            Credential = GoogleCredential.FromFile(firebaseKeyPath)
        });
        Log.Information("Firebase Admin initialized from local JSON file.");
    }
    else
    {
        Log.Warning("Firebase Service Account JSON not found. Push notifications will not work.");
    }
}

// External AI & Media Services
builder.Services.AddScoped<IAiUsageBudgetService, AiUsageBudgetService>();
builder.Services.AddScoped<IUserUsageBudgetService, UserUsageBudgetService>();
builder.Services.AddScoped<IUserBudgetAdminService, UserBudgetAdminService>();
builder.Services.AddScoped<IAiMetricsService, AiMetricsService>();
if (aiVocabularyLiveEnabled && providerReleaseGateSatisfied)
{
    builder.Services.AddHttpClient<GeminiAiService>()
        .AddWordSoulExternalProviderResilience("ai-vocabulary-provider");
    builder.Services.AddScoped<IAiVocabularyContentService>(serviceProvider =>
        new AiBudgetedVocabularyContentService(
            serviceProvider.GetRequiredService<GeminiAiService>(),
            serviceProvider.GetRequiredService<IAiUsageBudgetService>()));
}
else
    builder.Services.AddSingleton<IAiVocabularyContentService, DisabledAiVocabularyContentService>();

if (aiLanguageCoachLiveEnabled && providerReleaseGateSatisfied)
{
    builder.Services.AddHttpClient<GeminiLanguageCoachService>()
        .AddWordSoulExternalProviderResilience("ai-language-coach-provider", TimeSpan.FromSeconds(30));
    builder.Services.AddScoped<IAiLanguageCoachService>(serviceProvider =>
    {
        var budgeted = new AiBudgetedLanguageCoachService(
            serviceProvider.GetRequiredService<GeminiLanguageCoachService>(),
            serviceProvider.GetRequiredService<IAiUsageBudgetService>(),
            serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<WordSoul.Application.Configuration.AiMetricsOptions>>());
        return new CachedAiLanguageCoachService(
            budgeted,
            serviceProvider.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>(),
            serviceProvider.GetRequiredService<ILogger<CachedAiLanguageCoachService>>());
    });
}
else
    builder.Services.AddSingleton<IAiLanguageCoachService, DisabledAiLanguageCoachService>();

if (aiMediaLiveEnabled && providerReleaseGateSatisfied)
{
    builder.Services.AddHttpClient<GeminiImageGenerationService>()
        .AddWordSoulExternalProviderResilience("ai-image-provider", TimeSpan.FromSeconds(60));
    builder.Services.AddScoped<IAiImageGenerationService>(serviceProvider =>
        new AiBudgetedImageGenerationService(
            serviceProvider.GetRequiredService<GeminiImageGenerationService>(),
            serviceProvider.GetRequiredService<IAiUsageBudgetService>(),
            serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<WordSoul.Application.Configuration.AiMetricsOptions>>()));

    builder.Services.AddHttpClient<GeminiMusicGenerationService>()
        .AddWordSoulExternalProviderResilience("ai-music-provider", TimeSpan.FromSeconds(120));
    builder.Services.AddScoped<IAiMusicGenerationService>(serviceProvider =>
        new AiBudgetedMusicGenerationService(
            serviceProvider.GetRequiredService<GeminiMusicGenerationService>(),
            serviceProvider.GetRequiredService<IAiUsageBudgetService>(),
            serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<WordSoul.Application.Configuration.AiMetricsOptions>>()));
}
else
{
    builder.Services.AddSingleton<IAiImageGenerationService, DisabledAiImageGenerationService>();
    builder.Services.AddSingleton<IAiMusicGenerationService, DisabledAiMusicGenerationService>();
}
builder.Services.AddScoped<IAiContentModerationService, AiContentModerationService>();
builder.Services.AddScoped<IAiContentCollaborationService, AiContentCollaborationService>();
builder.Services.AddScoped<IAiStagingGovernanceService, AiStagingGovernanceService>();
if (imageSearchLiveEnabled && providerReleaseGateSatisfied)
    builder.Services.AddHttpClient<IImageSearchService, UnsplashImageSearchService>()
        .AddWordSoulExternalProviderResilience("image-search-provider");
else
    builder.Services.AddSingleton<IImageSearchService, DisabledImageSearchService>();
if (ttsLiveEnabled && providerReleaseGateSatisfied)
{
    builder.Services.AddSingleton<ITtsAudioProvider, AzureTtsAudioProvider>();
    builder.Services.AddSingleton<ITtsAssetStore, AzureBlobTtsAssetStore>();
    builder.Services.AddSingleton<ITtsSynthesisService, TtsSynthesisService>();
}
else
{
    builder.Services.AddSingleton<ITtsSynthesisService, DisabledTtsSynthesisService>();
}
builder.Services.AddScoped<IGoogleOAuthService, GoogleOAuthService>();


// ── Rate Limiting ────────────────────────────────────────────────────────────
// Registered AFTER Redis and BEFORE builder.Build().
// All 7 policies are config-driven via RateLimitingOptions (appsettings.json).
builder.Services.AddWordSoulRateLimiting(builder.Configuration);

var app = builder.Build();

//Configure the HTTP request pipeline.
// 1. OpenAPI/Scalar (không cần CORS)
app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.WithTitle("WordSoul API");
    options.WithTheme(ScalarTheme.Purple);
});
app.MapGet(ApiRoutes.Root, () => Results.Redirect(ApiRoutes.ScalarReference))
   .DisableRateLimiting();

// ╔══════════════════════════════════════════════════════════════════════════╗
// ║  MIDDLEWARE PIPELINE ORDER — WordSoulApi                               ║
// ║                                                                        ║
// ║  1. GlobalExceptionMiddleware  — outermost, catches ALL downstream     ║
// ║     exceptions including 429s that bubble up unexpectedly.             ║
// ║  2. StatusCodePages            — canonical body for empty 4xx/5xx       ║
// ║  3. SerilogRequestLogging      — log after exception handler wraps it  ║
// ║  4. RequestResponseLogging     — detailed body logging                 ║
// ║  5. ActivityTrackingMiddleware — user last-seen telemetry              ║
// ║  6. CORS                       — must precede HTTPS redirect so        ║
// ║     OPTIONS preflight is not redirected                                ║
// ║  7. HTTPS redirect             — production only                       ║
// ║  8. UseRateLimiter             — AFTER exception handler (so 429       ║
// ║     responses are logged) but BEFORE authentication.                   ║
// ║     WHY before auth: the "auth-endpoints" policy partitions by IP and  ║
// ║     acts on login/register before any identity is resolved.            ║
// ║     The "authenticated-user" policy uses claims extracted by           ║
// ║     UseAuthentication, but because the policy factory runs lazily on   ║
// ║     each request, the JWT has already been parsed by the time the      ║
// ║     limiter inspects HttpContext.User. Placing UseRateLimiter here     ║
// ║     ensures the 429 response bypasses UseAuthorization (no 401        ║
// ║     interference) and that the GlobalExceptionMiddleware can log it.   ║
// ║  9. UseAuthentication + UseAuthorization                               ║
// ╚══════════════════════════════════════════════════════════════════════════╝

// 1. Global Exception Handler (must be FIRST to catch everything downstream)
app.UseWordSoulProblemDetails();

// 3. HTTP request logging
app.UseSerilogRequestLogging();

// 4. Detailed Request/Response logging
app.UseMiddleware<RequestResponseLoggingMiddleware>();

// 5. User activity tracking
app.UseMiddleware<ActivityTrackingMiddleware>();

// 6. CORS must be before HTTPS redirect
// On Azure App Service, HTTPS is terminated at the load balancer, so
// UseHttpsRedirection would redirect OPTIONS preflight before CORS processes it.
app.UseCors("AllowFrontend");

// 7. HTTPS redirect (production/staging only — not when developing locally)
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

// 8. Rate Limiting — placed AFTER exception middleware (so 429 responses are
//    properly logged) and BEFORE authentication (so IP-based auth endpoint
//    protection works without requiring a valid JWT first).
app.UseRateLimiter();

// 9. Auth
app.UseAuthentication();
app.UseAuthorization();

// 10. Controllers — no global rate limiting policy here; individual endpoints
//    are decorated with [EnableRateLimiting("policy-name")] attributes.
app.MapControllers();

// 11. Health check endpoints — explicitly exempt from rate limiting.
//     These are called by platform probes (Render/Koyeb/Azure) and verify DB connection.
app.MapGet("/health", async (WordSoulDbContext db) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync();
        return canConnect
            ? Results.Ok(new { status = "healthy", database = "connected", provider = db.Database.ProviderName })
            : Results.Problem(statusCode: 503, title: "Database connection failed");
    }
    catch (Exception ex)
    {
        return Results.Problem(statusCode: 503, title: ex.Message);
    }
}).DisableRateLimiting();

app.MapGet("/healthz", () => Results.Ok(new { status = "healthy" }))
   .DisableRateLimiting();

// 12. SignalR Hubs — MUST use DisableRateLimiting on the negotiate path.
//     Rate limiting the /negotiate endpoint breaks SignalR connection establishment
//     because the client retries negotiation aggressively and will hit limits
//     before the real-time connection can be established.
app.MapHub<NotificationHub>(ApiRoutes.NotificationHub)
   .RequireCors("AllowFrontend")
   .DisableRateLimiting();  // ← critical: negotiate + hub traffic must not be rate-limited
app.MapHub<BattleHub>(ApiRoutes.BattleHub)
   .RequireCors("AllowFrontend")
   .DisableRateLimiting();  // ← critical: same reason
app.MapHub<AiContentCollaborationHub>(ApiRoutes.AiContentCollaborationHub)
   .RequireCors("AllowFrontend")
   .DisableRateLimiting();

// 13. Migration
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WordSoulDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        if (db.Database.IsSqlServer())
        {
            logger.LogInformation("Đang chạy database migration (SQL Server)...");
            db.Database.Migrate();
            logger.LogInformation("Migration hoàn thành.");
        }
        else if (db.Database.IsNpgsql())
        {
            var directConnStr = app.Configuration.GetConnectionString("PostgreSqlDirect");
            if (!string.IsNullOrWhiteSpace(directConnStr))
            {
                logger.LogInformation("Đang chạy database migration qua direct connection (PostgreSQL)...");
                var directOptions = new DbContextOptionsBuilder<WordSoulDbContext>()
                    .UseNpgsql(directConnStr, b => b.MigrationsAssembly("WordSoul.Infrastructure.PostgreSql"))
                    .Options;
                using var directDb = new WordSoulDbContext(directOptions);
                directDb.Database.Migrate();
            }
            else
            {
                logger.LogInformation("Đang chạy database migration (PostgreSQL)...");
                db.Database.Migrate();
            }
            logger.LogInformation("Migration hoàn thành.");
        }

        var bootstrap = scope.ServiceProvider.GetRequiredService<ICleanDeployBootstrapService>();
        await bootstrap.BootstrapAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Lỗi khi chạy migration.");
        throw;
    }
}

app.Run();
