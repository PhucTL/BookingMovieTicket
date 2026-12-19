using BookingMovieTicket.Contracts.Enums;
using System;

namespace BookingMovieTicket.Contracts.DTOs.Chat.Response;

/// <summary>
/// Phản hồi từ AI Booking Assistant
/// </summary>
public class ChatResponse
{
    /// <summary>
    /// Mã phiên hội thoại 
    /// </summary>
    public Guid SessionId { get; set; }

    /// <summary>
    /// Câu trả lời của AI Assistant 
    /// </summary>
    public string Reply { get; set; } = string.Empty;

    /// <summary>
    /// Loại hành động đặc biệt đi kèm
    /// </summary>
    public ChatActionType ActionType { get; set; } = ChatActionType.None;

    /// <summary>
    /// Dữ liệu cấu trúc đính kèm (URL PayOS, mã QR, danh sách vé..) để Frontend hiển thị Widget
    /// </summary>
    public object? ActionData { get; set; }

    /// <summary>
    /// Thời gian tạo tin nhắn
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

