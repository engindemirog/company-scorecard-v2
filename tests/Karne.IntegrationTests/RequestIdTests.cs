using System.Collections.Concurrent;
using System.Diagnostics;

namespace Karne.IntegrationTests;

/// <summary>İstemcinin `X-Request-Id`'si istek izine etiket olarak bağlanır; biçim dışı değer yok sayılır (review 2, L-2).</summary>
[Trait("Category", "Integration")]
public class RequestIdTests(PostgresFixture postgres)
{
    [Fact]
    public async Task RequestId_Valid_IsTaggedOnTrace_InvalidIsIgnored()
    {
        var ct = TestContext.Current.CancellationToken;
        var valid = Guid.NewGuid().ToString();
        var invalid = "kotu id!" + Guid.NewGuid().ToString("N");

        // Sunucu aktiviteyi yanıt döndükten SONRA kapatır: yanıtı beklemek yetmez, aktivitenin kapanması beklenir
        // (R-03 — eski sürüm bu yarışta ara sıra düşüyordu). İstek, bilinen bir trace id ile gönderilir; dinleyici
        // aynı süreçteki diğer test sunucularının aktivitelerini trace id ile ayırır.
        var stopped = new ConcurrentDictionary<ActivityTraceId, TaskCompletionSource<Activity>>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a =>
            {
                if (stopped.TryGetValue(a.TraceId, out var done))
                {
                    done.TrySetResult(a);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();

        async Task<Activity> SendAsync(string requestId)
        {
            var traceId = ActivityTraceId.CreateRandom();
            var done = stopped.GetOrAdd(traceId, _ => new TaskCompletionSource<Activity>(TaskCreationOptions.RunContinuationsAsynchronously));
            var req = ApiFactory.Get("/api/scorecard", null);
            req.Headers.TryAddWithoutValidation("traceparent", $"00-{traceId}-{ActivitySpanId.CreateRandom()}-01");
            req.Headers.TryAddWithoutValidation("X-Request-Id", requestId);
            await client.SendAsync(req, ct);
            return await done.Task.WaitAsync(TimeSpan.FromSeconds(30), ct);
        }

        (await SendAsync(valid)).GetTagItem("karne.request_id").ShouldBe(valid);
        (await SendAsync(invalid)).GetTagItem("karne.request_id").ShouldBeNull();
    }
}
