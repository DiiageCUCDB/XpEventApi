using DevFest.Application.Modules.Identity;
using DevFest.Redis.Configuration;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace DevFest.Infrastructure.Modules.Identity;

/// <summary>
/// Refresh tokens in Redis, keyed by their hash. A token works once; presenting a rotated token again
/// revokes its whole family. Scripts keep each operation atomic (single Redis node, not Cluster).
/// </summary>
public sealed class RedisRefreshTokenStore(IConnectionMultiplexer redis, IOptions<RedisOptions> options)
    : IRefreshTokenStore
{
    // KEYS: token, family. ARGV: userId, familyId, ttl.
    private const string IssueScript = """
        redis.call('HSET', KEYS[1], 'user', ARGV[1], 'family', ARGV[2], 'used', '0')
        redis.call('EXPIRE', KEYS[1], ARGV[3])
        redis.call('SET', KEYS[2], '1', 'EX', ARGV[3])
        """;

    // KEYS: old token, new token. ARGV: ttl, family key prefix.
    private const string RotateScript = """
        local state = redis.call('HMGET', KEYS[1], 'user', 'family', 'used')
        if not state[1] then return {'unknown'} end
        local family = ARGV[2] .. state[2]
        if redis.call('EXISTS', family) == 0 then return {'unknown'} end
        if state[3] == '1' then
            redis.call('DEL', family)
            return {'reused', state[1], state[2]}
        end
        redis.call('HSET', KEYS[1], 'used', '1')
        redis.call('HSET', KEYS[2], 'user', state[1], 'family', state[2], 'used', '0')
        redis.call('EXPIRE', KEYS[2], ARGV[1])
        redis.call('EXPIRE', family, ARGV[1])
        return {'ok', state[1], state[2]}
        """;

    // KEYS: token. ARGV: family key prefix.
    private const string RevokeScript = """
        local family = redis.call('HGET', KEYS[1], 'family')
        if family then redis.call('DEL', ARGV[1] .. family) end
        """;

    private readonly RedisOptions _options = options.Value;

    private IDatabase Db => redis.GetDatabase(_options.Database);
    private string FamilyPrefix => $"{_options.KeyPrefix}refresh-family:";
    private RedisKey TokenKey(string hash) => $"{_options.KeyPrefix}refresh:{hash}";

    public Task IssueAsync(string tokenHash, Guid userId, Guid familyId, int ttlSeconds,
        CancellationToken ct = default) =>
        Db.ScriptEvaluateAsync(IssueScript,
            [TokenKey(tokenHash), FamilyPrefix + familyId.ToString("N")],
            [userId.ToString("N"), familyId.ToString("N"), ttlSeconds]).WaitAsync(ct);

    public async Task<RotateResult> RotateAsync(string oldHash, string newHash, int ttlSeconds,
        CancellationToken ct = default)
    {
        var reply = await Db.ScriptEvaluateAsync(RotateScript,
            [TokenKey(oldHash), TokenKey(newHash)],
            [ttlSeconds, FamilyPrefix]).WaitAsync(ct);
        var values = (RedisResult[])reply!;

        var status = (string)values[0]! switch
        {
            "ok" => RotateStatus.Ok,
            "reused" => RotateStatus.Reused,
            _ => RotateStatus.Unknown,
        };

        return status == RotateStatus.Unknown
            ? new RotateResult(status, Guid.Empty, Guid.Empty)
            : new RotateResult(status, Guid.Parse((string)values[1]!), Guid.Parse((string)values[2]!));
    }

    public Task RevokeByTokenAsync(string tokenHash, CancellationToken ct = default) =>
        Db.ScriptEvaluateAsync(RevokeScript, [TokenKey(tokenHash)], [FamilyPrefix]).WaitAsync(ct);
}
