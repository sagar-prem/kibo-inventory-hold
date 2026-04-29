using System.Text.Json;
using InventoryHold.Domain.Abstractions;
using InventoryHold.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace InventoryHold.Infrastructure.Caching;

public sealed class RedisCacheStore : ICacheStore, IDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IConnectionMultiplexer _mux;
    private readonly ILogger<RedisCacheStore> _logger;

    public RedisCacheStore(IOptions<RedisOptions> options, ILogger<RedisCacheStore> logger)
    {
        _logger = logger;
        var config = ConfigurationOptions.Parse(options.Value.ConnectionString);
        config.AbortOnConnectFail = false;
        config.ConnectRetry = 3;
        _mux = ConnectionMultiplexer.Connect(config);
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default) where T : class
    {
        try
        {
            var db = _mux.GetDatabase();
            var value = await db.StringGetAsync(key);
            if (value.IsNullOrEmpty) return null;
            return JsonSerializer.Deserialize<T>((string)value!, Json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis GET failed for key {Key}", key);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken ct = default) where T : class
    {
        try
        {
            var db = _mux.GetDatabase();
            var payload = JsonSerializer.Serialize(value, Json);
            await db.StringSetAsync(key, payload, ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis SET failed for key {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            var db = _mux.GetDatabase();
            await db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis DEL failed for key {Key}", key);
        }
    }

    public void Dispose() => _mux.Dispose();
}
