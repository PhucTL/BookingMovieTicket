using BookingMovieTicket.Contracts.DTOs.Chat.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI.Session;

public interface IChatSessionService
{
    /// <summary>
    /// Lưu thêm một tin nhắn vào lịch sử hội thoại trên Redis và gia hạn thời gian sống (TTL 30 phút)
    /// </summary>
    Task AppendMessageAsync(string userKey, Guid sessionId, ChatMessageRecord message, TimeSpan? expiry = null);

    /// <summary>
    /// Lấy danh sách tin nhắn gần nhất của phiên hội thoại để làm ngữ cảnh (Context) cho AI
    /// </summary>
    Task<List<ChatMessageRecord>> GetSessionHistoryAsync(string userKey, Guid sessionId, int maxMessages = 15);

    /// <summary>
    /// Xóa toàn bộ lịch sử của phiên hội thoại
    /// </summary>
    Task ClearSessionAsync(string userKey, Guid sessionId);
}

