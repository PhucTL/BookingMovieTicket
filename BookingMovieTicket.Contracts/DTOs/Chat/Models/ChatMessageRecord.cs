using BookingMovieTicket.Contracts.Enums;
using System;

namespace BookingMovieTicket.Contracts.DTOs.Chat.Models;

/// <summary>
/// Bản ghi tin nhắn đơn lẻ được lưu trữ trong Redis Session History
/// </summary>
public class ChatMessageRecord
{
    /// <summary>
    /// Vai trò: "user" | "assistant" | "system"
    /// </summary>
    public string Role { get; set; } = "user";

    /// <summary>
    /// Nội dung tin nhắn
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Loại hành động đính kèm 
    /// </summary>
    public ChatActionType ActionType { get; set; } = ChatActionType.None;

    /// <summary>
    /// Dữ liệu JSON đi kèm
    /// </summary>
    public string? ActionDataJson { get; set; }

    /// <summary>
    /// Thời gian tạo tin nhắn
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

