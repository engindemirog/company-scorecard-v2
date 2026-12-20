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
        var tagged = new ConcurrentBag<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = s => s.Name == "Microsoft.AspNetCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = a =>
            {
                if (a.GetTagItem("karne.request_id") is string id)
                {
                    tagged.Add(id);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        await using var api = await ApiFactory.StartAsync(postgres);
        var client = api.Browser();

        foreach (var id in new[] { valid, invalid })
        {
            var req = ApiFactory.Get("/api/scorecard", null);
            req.Headers.TryAddWithoutValidation("X-Request-Id", id);
            await client.SendAsync(req, ct);
        }

        tagged.ShouldContain(valid);
        tagged.ShouldNotContain(invalid);
    }
}
