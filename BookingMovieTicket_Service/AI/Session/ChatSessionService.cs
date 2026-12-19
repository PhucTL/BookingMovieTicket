using BookingMovieTicket.Contracts.DTOs.Chat.Models;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI.Session;

public class ChatSessionService : IChatSessionService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<ChatSessionService> _logger;
    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(30);

    public ChatSessionService(IConnectionMultiplexer redis, ILogger<ChatSessionService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    private IDatabase? GetDatabase()
    {
        try
        {
            if (_redis.IsConnected)
            {
                return _redis.GetDatabase();
            }
            _logger.LogWarning("Redis is not connected for ChatSessionService.");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get Redis database instance in ChatSessionService.");
            return null;
        }
    }

    private static string GetRedisKey(string userKey, Guid sessionId) => $"chat:session:{userKey}:{sessionId}";

    public async Task AppendMessageAsync(string userKey, Guid sessionId, ChatMessageRecord message, TimeSpan? expiry = null)
    {
        try
        {
            var db = GetDatabase();
            if (db == null) return;

            var key = GetRedisKey(userKey, sessionId);
            var json = JsonSerializer.Serialize(message);

            await db.ListRightPushAsync(key, json);

            await db.KeyExpireAsync(key, expiry ?? DefaultExpiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi lưu tin nhắn chat vào Redis cho SessionId={SessionId}", sessionId);
        }
    }

    public async Task<List<ChatMessageRecord>> GetSessionHistoryAsync(string userKey, Guid sessionId, int maxMessages = 15)
    {
        var result = new List<ChatMessageRecord>();
        try
        {
            var db = GetDatabase();
            if (db == null) return result;

            var key = GetRedisKey(userKey, sessionId);
            var length = await db.ListLengthAsync(key);
            if (length == 0) return result;

            long start = Math.Max(0, length - maxMessages);
            var values = await db.ListRangeAsync(key, start, -1);

            foreach (var val in values)
            {
                if (val.HasValue)
                {
                    var msg = JsonSerializer.Deserialize<ChatMessageRecord>(val.ToString()!);
                    if (msg != null)
                    {
                        result.Add(msg);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi đọc lịch sử chat từ Redis cho SessionId={SessionId}", sessionId);
        }

        return result;
    }

    public async Task ClearSessionAsync(string userKey, Guid sessionId)
    {
        try
        {
            var db = GetDatabase();
            if (db == null) return;

            var key = GetRedisKey(userKey, sessionId);
            await db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xóa phiên chat trong Redis cho SessionId={SessionId}", sessionId);
        }
    }
}

