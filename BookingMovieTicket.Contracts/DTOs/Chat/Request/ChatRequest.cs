using System;
using System.ComponentModel.DataAnnotations;

namespace BookingMovieTicket.Contracts.DTOs.Chat.Request;

/// <summary>
/// Yêu cầu gửi tin nhắn đến AI Booking Assistant
/// </summary>
public class ChatRequest
{
    /// <summary>
    /// Mã phiên hội thoại. Nếu để trống, hệ thống sẽ tự sinh SessionId mới cho người dùng.
    /// </summary>
    public Guid? SessionId { get; set; }

    /// <summary>
    /// Nội dung tin nhắn của người dùng
    /// </summary>
    [Required(ErrorMessage = "Nội dung tin nhắn không được để trống.")]
    public string Message { get; set; } = string.Empty;
}

