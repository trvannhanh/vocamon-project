using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhaseCSqlVerification;
using WordSoul.Infrastructure.Services;

try
{
    Verification.Require(args.Length is 5 or 6, "INVALID_ARGUMENTS");
    var command = args[0];
    Verification.Require(command is "seed" or "cas" or "deliver" or "verify", "INVALID_COMMAND");
    var connection = Verification.ConnectionString(args[1], args[2]);
    var runId = Guid.ParseExact(args[3], "N");
    var folder = Path.GetFullPath(args[4]);
    var allowed = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../obj/phase-c-sql", runId.ToString("N")));
    Verification.Require(string.Equals(folder, allowed, StringComparison.OrdinalIgnoreCase), "INVALID_RUN_DIRECTORY");
    var worker = args.Length == 6 ? args[5] : "";
    Verification.Require(command is "cas" or "deliver" ? worker is "1" or "2" : worker == "", "INVALID_WORKER");
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
    using var cache = HarnessCache.FromFolder(folder, runId);
    await using var db = Verification.Open(connection);
    await Verification.PreflightAsync(db);
    if (command == "seed")
    {
        if (cache.UsesRedis) await cache.ProbeAsync(timeout.Token);
        var seeded = await Verification.SeedAsync(db, runId);
        if (cache.UsesRedis) await cache.PrimeAsync(seeded.SetId, timeout.Token);
        await File.WriteAllTextAsync(Path.Combine(folder, "fixture.json"), JsonSerializer.Serialize(seeded));
        Console.WriteLine("SQL_SEED_ROLLBACK_AND_SNAPSHOT_PASS");
        return 0;
    }
    var fixture = JsonSerializer.Deserialize<Fixture>(await File.ReadAllTextAsync(Path.Combine(folder, "fixture.json")))!;
    Verification.Require(fixture.RunId == runId && fixture.EventIds.Length == 2, "INVALID_FIXTURE");
    await Verification.ValidateFixtureAsync(db, fixture);
    if (command == "cas")
    {
        var item = await Verification.ItemAsync(db, fixture);
        Verification.Require(item.CurrentStageIndex == 0, "CAS_START_STAGE_INVALID");
        var before = item.ConcurrencyToken;
        await BarrierAsync("cas", worker);
        item.CurrentStageIndex = 1;
        item.ConcurrencyToken = Guid.NewGuid();
        var outcome = "saved";
        try { await db.SaveChangesAsync(timeout.Token); }
        catch (DbUpdateConcurrencyException) { outcome = "conflict"; }
        await ResultAsync("cas", new { Worker = worker, ProcessId = Environment.ProcessId, Outcome = outcome, OriginalToken = before });
    }
    else if (command == "deliver")
    {
        if (cache.UsesRedis) await cache.WitnessAsync(fixture.SetId, timeout.Token);
        await BarrierAsync("deliver", worker);
        var retries = 0;
        foreach (var id in new[] { fixture.EventIds[1], fixture.EventIds[0], fixture.EventIds[1] })
        {
            for (var attempt = 0; ; attempt++)
            {
                // A fresh context prevents stale state from surviving a failed SQL transaction.
                await using var deliveryDb = Verification.Open(connection);
                try
                {
                    await new SetMutationDeliveryService(deliveryDb, cache.Cache).DeliverAsync(id, timeout.Token);
                    break;
                }
                catch (Exception ex) when (attempt < 5 && Verification.Retryable(ex))
                {
                    retries++;
                    await Task.Delay(100 * (attempt + 1) + int.Parse(worker) * 37, timeout.Token);
                }
            }
        }
        await ResultAsync("deliver", new { Worker = worker, ProcessId = Environment.ProcessId, Outcome = "delivered", Retries = retries,
            CacheNamespace = cache.KeyNamespace, SawSharedLesson = cache.UsesRedis });
    }
    else
    {
        var cas = new[] { ReadResult("cas", "1"), ReadResult("cas", "2") };
        Verification.Require(cas.Select(r => r.GetProperty("ProcessId").GetInt32()).Distinct().Count() == 2, "CAS_PROCESSES_NOT_DISTINCT");
        Verification.Require(cas.Select(r => r.GetProperty("OriginalToken").GetGuid()).Distinct().Count() == 1, "CAS_NOT_SAME_ORIGINAL_TOKEN");
        Verification.Require(cas.Select(r => r.GetProperty("Outcome").GetString()).Order().SequenceEqual(new[] { "conflict", "saved" }), "CAS_OUTCOMES_INVALID");
        var delivery = new[] { ReadResult("deliver", "1"), ReadResult("deliver", "2") };
        Verification.Require(delivery.Select(r => r.GetProperty("ProcessId").GetInt32()).Distinct().Count() == 2 &&
            delivery.All(r => r.GetProperty("Outcome").GetString() == "delivered"), "DELIVERY_PROCESSES_INVALID");
        await Verification.VerifyDeliveryAsync(db, fixture);
        if (cache.UsesRedis)
        {
            Verification.Require(delivery.All(r => r.GetProperty("SawSharedLesson").GetBoolean() &&
                r.GetProperty("CacheNamespace").GetString() == cache.KeyNamespace), "REDIS_WORKER_WITNESS_INVALID");
            await cache.VerifyInvalidationAsync(fixture.SetId, timeout.Token);
        }
        await File.WriteAllTextAsync(Path.Combine(folder, "summary.json"), JsonSerializer.Serialize(new {
            Status = "PASS", Database = args[2], RunId = runId, fixture.SetId, fixture.SessionId,
            Cas = cas, Delivery = delivery, InboxClaims = 4, CursorVersion = 2,
            Cache = cache.UsesRedis ? "isolated Redis; shared lesson invalidated; control key preserved" : "process-local memory; Redis not verified",
            CacheNamespace = cache.KeyNamespace,
            Scope = "mutation rollback/snapshot, item CAS, outbox replay/out-of-order; completion rewards not verified"
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine("SQL_MULTIPROCESS_PASS: CAS saved=1 conflict=1; inbox=4; cursor=2; snapshot/order/SRS preserved.");
        if (cache.UsesRedis) Console.WriteLine("REDIS_MULTIPROCESS_PASS: both workers saw shared lesson; invalidation observed; control key preserved.");
    }
    return 0;

    async Task BarrierAsync(string phase, string id)
    {
        await File.WriteAllTextAsync(Path.Combine(folder, $"{phase}-{id}.ready"), Environment.ProcessId.ToString());
        while (!File.Exists(Path.Combine(folder, $"{phase}.start"))) await Task.Delay(50, timeout.Token);
    }
    Task ResultAsync(string phase, object result) => File.WriteAllTextAsync(Path.Combine(folder, $"{phase}-{worker}.json"), JsonSerializer.Serialize(result));
    JsonElement ReadResult(string phase, string id) => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(folder, $"{phase}-{id}.json")));
}
catch (Exception ex)
{
    // No connection strings, SQL text, application content or raw exception payloads in receipts.
    var code = ex is InvalidOperationException && System.Text.RegularExpressions.Regex.IsMatch(ex.Message, @"\A[A-Z0-9_]+\z")
        ? ex.Message : ex.GetType().Name;
    var sqlError = ex as SqlException ?? ex.InnerException as SqlException;
    Console.Error.WriteLine($"SQL_VERIFICATION_FAILED: {code}" + (sqlError is null ? "" : $"; SQL number={sqlError.Number}"));
    return 1;
}
