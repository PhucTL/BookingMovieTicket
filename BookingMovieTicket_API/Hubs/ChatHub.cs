using BookingMovieTicket.Contracts.DTOs.Chat.Request;
using BookingMovieTicket.Contracts.Enums;
using BookingMovieTicket_Service.AI;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace BookingMovieTicket_API.Hubs;

public class ChatHub : Hub
{
    private readonly IAIChatService _aiChatService;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(IAIChatService aiChatService, ILogger<ChatHub> logger)
    {
        _aiChatService = aiChatService;
        _logger = logger;
    }

    /// <summary>
    /// Gửi tin nhắn và nhận phản hồi Streaming token-by-token qua SignalR
    /// </summary>
    public async Task SendMessage(ChatRequest request)
    {
        var userKey = GetUserKey();
        var sessionId = request.SessionId ?? Guid.NewGuid();
        request.SessionId = sessionId;

        ChatActionType finalActionType = ChatActionType.None;
        object? finalActionData = null;

        try
        {
            await foreach (var chunk in _aiChatService.StreamMessageAsync(
                userKey,
                request,
                (actionType, actionData) =>
                {
                    finalActionType = actionType;
                    finalActionData = actionData;
                }))
            {
                await Clients.Caller.SendAsync("ReceiveChunk", chunk);
            }

            await Clients.Caller.SendAsync("ChatComplete", new
            {
                sessionId = sessionId,
                actionType = finalActionType,
                actionData = finalActionData
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi stream tin nhắn qua ChatHub.");
            await Clients.Caller.SendAsync("ReceiveError", "Đã xảy ra lỗi khi tạo phản hồi từ AI.");
        }
    }

    private string GetUserKey()
    {
        var user = Context.User;
        var claim = user?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user?.FindFirst("sub")?.Value
                    ?? user?.FindFirst("userId")?.Value;

        if (!string.IsNullOrEmpty(claim))
        {
            return claim;
        }

        return $"guest_{Context.ConnectionId}";
    }
}

