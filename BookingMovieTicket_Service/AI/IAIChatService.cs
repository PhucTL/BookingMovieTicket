using BookingMovieTicket.Contracts.Common;
using BookingMovieTicket.Contracts.DTOs.Chat.Models;
using BookingMovieTicket.Contracts.DTOs.Chat.Request;
using BookingMovieTicket.Contracts.DTOs.Chat.Response;
using BookingMovieTicket.Contracts.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI;

public interface IAIChatService
{
    /// <summary>
    /// Gửi tin nhắn đàm thoại với AI Booking Assistant và nhận phản hồi dạng hoàn chỉnh
    /// </summary>
    Task<ApiResponse<ChatResponse>> SendMessageAsync(string userKey, ChatRequest request);

    /// <summary>
    /// Gửi tin nhắn và nhận phản hồi dạng Streaming từng token (dành cho SignalR)
    /// </summary>
    IAsyncEnumerable<string> StreamMessageAsync(
        string userKey,
        ChatRequest request,
        Action<ChatActionType, object?>? onActionDetected = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lấy lịch sử hội thoại của một phiên chat từ Redis
    /// </summary>
    Task<ApiResponse<List<ChatMessageRecord>>> GetSessionHistoryAsync(string userKey, Guid sessionId);

    /// <summary>
    /// Xóa toàn bộ lịch sử hội thoại của một phiên chat trong Redis
    /// </summary>
    Task<ApiResponse<string>> ClearSessionAsync(string userKey, Guid sessionId);
}
