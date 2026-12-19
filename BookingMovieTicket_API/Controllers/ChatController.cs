using BookingMovieTicket.Contracts.Common;
using BookingMovieTicket.Contracts.DTOs.Chat.Models;
using BookingMovieTicket.Contracts.DTOs.Chat.Request;
using BookingMovieTicket.Contracts.DTOs.Chat.Response;
using BookingMovieTicket_Service.AI;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BookingMovieTicket_API.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController : ControllerBase
{
    private readonly IAIChatService _aiChatService;

    public ChatController(IAIChatService aiChatService)
    {
        _aiChatService = aiChatService;
    }

    /// <summary>
    /// Gửi tin nhắn đàm thoại với AI Booking Assistant 
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<ChatResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ChatResponse>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendMessage([FromBody] ChatRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ApiResponse<ChatResponse>.ErrorResult("Dữ liệu tin nhắn không hợp lệ."));
        }

        var userKey = GetUserKey(request.SessionId);
        var result = await _aiChatService.SendMessageAsync(userKey, request);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Lấy toàn bộ lịch sử trò chuyện của một phiên chat từ Redis
    /// </summary>
    [HttpGet("sessions/{sessionId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<List<ChatMessageRecord>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessionHistory([FromRoute] Guid sessionId)
    {
        var userKey = GetUserKey(sessionId);
        var result = await _aiChatService.GetSessionHistoryAsync(userKey, sessionId);
        return Ok(result);
    }

    /// <summary>
    /// Xóa toàn bộ lịch sử tin nhắn của một phiên chat
    /// </summary>
    [HttpDelete("sessions/{sessionId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ClearSession([FromRoute] Guid sessionId)
    {
        var userKey = GetUserKey(sessionId);
        var result = await _aiChatService.ClearSessionAsync(userKey, sessionId);
        return Ok(result);
    }

    private string GetUserKey(Guid? sessionId)
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? User.FindFirst("sub")?.Value
                    ?? User.FindFirst("userId")?.Value;

        if (!string.IsNullOrEmpty(claim))
        {
            return claim;
        }

        return sessionId.HasValue ? $"guest_{sessionId.Value}" : "guest_default";
    }
}

