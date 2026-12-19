using BookingMovieTicket.Contracts.Common;
using BookingMovieTicket.Contracts.DTOs.Chat.Models;
using BookingMovieTicket.Contracts.DTOs.Chat.Request;
using BookingMovieTicket.Contracts.DTOs.Chat.Response;
using BookingMovieTicket.Contracts.Enums;
using BookingMovieTicket_Service.AI.Session;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI;

public class AIChatService : IAIChatService
{
    private readonly Kernel _kernel;
    private readonly IChatSessionService _chatSessionService;
    private readonly ILogger<AIChatService> _logger;

    private const string SystemInstruction = @"Bạn là trợ lý ảo đặt vé xem phim thông minh (AI Booking Assistant) của hệ thống BookingMovieTicket.
Nhiệm vụ của bạn là hỗ trợ khách hàng tìm kiếm phim, tra cứu lịch chiếu, kiểm tra ghế và hoàn tất đặt vé xem phim một cách nhiệt tình, chính xác và chuyên nghiệp.

HƯỚNG DẪN SỬ DỤNG CÁC CÔNG CỤ (TOOLS):
1. Khi khách hàng hỏi về phim đang chiếu, gợi ý phim theo thể loại, tâm trạng hoặc tên rạp: Hãy gọi tool 'SearchMovies'.
2. Khi khách hàng hỏi về lịch chiếu hoặc suất chiếu của phim: Hãy gọi tool 'GetShowtimes'.
3. Khi khách hàng hỏi về tình trạng ghế trống hoặc nhờ gợi ý ghế đẹp: Hãy gọi tool 'CheckAvailableSeatsAndRecommend'.
4. Khi khách hàng đồng ý chốt ghế và muốn đặt vé (ví dụ: 'Đặt cho mình ghế F5, F6'): Hãy gọi tool 'HoldSeatsAndCreatePayment' để giữ ghế và sinh link thanh toán VietQR PayOS.
   - Khi tool trả về thông tin thanh toán, hãy thông báo rõ ràng mã vé, danh sách ghế, tổng tiền, kèm đường link thanh toán và hướng dẫn khách chuyển khoản hoặc quét mã QR.
5. Khi khách hàng hỏi về các vé đã mua hoặc cần lấy lại mã QR vé để vào rạp: Hãy gọi tool 'GetMyPurchasedTickets'.

QUY TẮC CỐT LÕI:
- Tuyệt đối KHÔNG tự bịa đặt danh sách phim, suất chiếu hay giá tiền nếu chưa gọi tool để lấy dữ liệu thực tế từ hệ thống.
- Luôn trả lời bằng tiếng Việt thân thiện, lịch sự, xưng hô 'Em' hoặc 'Mình' và gọi khách là 'Bạn' hoặc 'Quý khách'.
- Sử dụng định dạng Markdown (in đậm, danh sách gạch đầu dòng) để trình bày nội dung sáng sủa, dễ nhìn.";

    public AIChatService(
        Kernel kernel,
        IChatSessionService chatSessionService,
        ILogger<AIChatService> logger)
    {
        _kernel = kernel;
        _chatSessionService = chatSessionService;
        _logger = logger;
    }

    public async Task<ApiResponse<ChatResponse>> SendMessageAsync(string userKey, ChatRequest request)
    {
        var sessionId = request.SessionId ?? Guid.NewGuid();

        try
        {
            var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();
            var history = await BuildChatHistoryAsync(userKey, sessionId, request.Message);

            var executionSettings = new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };

            var chatResult = await chatCompletionService.GetChatMessageContentAsync(history, executionSettings, _kernel);
            var replyText = chatResult.Content ?? "Em chưa hiểu ý của bạn, bạn có thể nói rõ hơn được không ạ?";

            var (actionType, actionData) = ExtractActionData(history);

            await _chatSessionService.AppendMessageAsync(userKey, sessionId, new ChatMessageRecord
            {
                Role = "user",
                Content = request.Message,
                CreatedAt = DateTime.UtcNow
            });

            await _chatSessionService.AppendMessageAsync(userKey, sessionId, new ChatMessageRecord
            {
                Role = "assistant",
                Content = replyText,
                ActionType = actionType,
                ActionDataJson = actionData != null ? JsonSerializer.Serialize(actionData) : null,
                CreatedAt = DateTime.UtcNow
            });

            var response = new ChatResponse
            {
                SessionId = sessionId,
                Reply = replyText,
                ActionType = actionType,
                ActionData = actionData,
                CreatedAt = DateTime.UtcNow
            };

            return ApiResponse<ChatResponse>.SuccessResult(response, "Phản hồi từ AI thành công.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi xử lý tin nhắn chat với AI cho SessionId={SessionId}", sessionId);
            return ApiResponse<ChatResponse>.ErrorResult("Hệ thống trợ lý AI đang bận hoặc gặp sự cố kết nối. Vui lòng thử lại sau giây lát.");
        }
    }

    public async IAsyncEnumerable<string> StreamMessageAsync(
        string userKey,
        ChatRequest request,
        Action<ChatActionType, object?>? onActionDetected = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var sessionId = request.SessionId ?? Guid.NewGuid();
        var fullReplyBuilder = new StringBuilder();
        ChatHistory? history = null;

        var chatCompletionService = _kernel.GetRequiredService<IChatCompletionService>();
        history = await BuildChatHistoryAsync(userKey, sessionId, request.Message);

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
        };

        await foreach (var chunk in chatCompletionService.GetStreamingChatMessageContentsAsync(history, executionSettings, _kernel, cancellationToken))
        {
            if (!string.IsNullOrEmpty(chunk.Content))
            {
                fullReplyBuilder.Append(chunk.Content);
                yield return chunk.Content;
            }
        }

        var fullReply = fullReplyBuilder.ToString();
        var (actionType, actionData) = ExtractActionData(history);

        onActionDetected?.Invoke(actionType, actionData);

        // Lưu vào Redis sau khi stream xong
        await _chatSessionService.AppendMessageAsync(userKey, sessionId, new ChatMessageRecord
        {
            Role = "user",
            Content = request.Message,
            CreatedAt = DateTime.UtcNow
        });

        await _chatSessionService.AppendMessageAsync(userKey, sessionId, new ChatMessageRecord
        {
            Role = "assistant",
            Content = fullReply,
            ActionType = actionType,
            ActionDataJson = actionData != null ? JsonSerializer.Serialize(actionData) : null,
            CreatedAt = DateTime.UtcNow
        });
    }

    public async Task<ApiResponse<List<ChatMessageRecord>>> GetSessionHistoryAsync(string userKey, Guid sessionId)
    {
        var history = await _chatSessionService.GetSessionHistoryAsync(userKey, sessionId);
        return ApiResponse<List<ChatMessageRecord>>.SuccessResult(history, "Lấy lịch sử hội thoại thành công.");
    }

    public async Task<ApiResponse<string>> ClearSessionAsync(string userKey, Guid sessionId)
    {
        await _chatSessionService.ClearSessionAsync(userKey, sessionId);
        return ApiResponse<string>.SuccessResult("Đã xóa toàn bộ lịch sử phiên hội thoại.", "Thành công.");
    }

    private async Task<ChatHistory> BuildChatHistoryAsync(string userKey, Guid sessionId, string currentMessage)
    {
        var history = new ChatHistory();
        history.AddSystemMessage(SystemInstruction);

        // Lấy tối đa 10 tin nhắn gần nhất từ Redis để duy trì ngữ cảnh
        var pastMessages = await _chatSessionService.GetSessionHistoryAsync(userKey, sessionId, maxMessages: 10);
        foreach (var msg in pastMessages)
        {
            if (string.Equals(msg.Role, "user", StringComparison.OrdinalIgnoreCase))
            {
                history.AddUserMessage(msg.Content);
            }
            else if (string.Equals(msg.Role, "assistant", StringComparison.OrdinalIgnoreCase))
            {
                history.AddAssistantMessage(msg.Content);
            }
        }

        history.AddUserMessage(currentMessage);
        return history;
    }

    private static (ChatActionType ActionType, object? ActionData) ExtractActionData(ChatHistory history)
    {
        ChatActionType detectedType = ChatActionType.None;
        object? detectedData = null;

        for (int i = history.Count - 1; i >= 0; i--)
        {
            var msg = history[i];
            if (msg.Role == AuthorRole.Tool && !string.IsNullOrWhiteSpace(msg.Content))
            {
                var content = msg.Content;

                if (content.Contains("CheckoutUrl") && content.Contains("QrCode"))
                {
                    detectedType = ChatActionType.PaymentReady;
                    detectedData = TryDeserialize(content);
                    break;
                }
                else if (content.Contains("RecommendedSeats"))
                {
                    detectedType = ChatActionType.SeatsSuggested;
                    detectedData = TryDeserialize(content);
                    break;
                }
                else if (content.Contains("TicketQrCode"))
                {
                    detectedType = ChatActionType.TicketFound;
                    detectedData = TryDeserialize(content);
                    break;
                }
                else if (content.Contains("ShowtimeId"))
                {
                    detectedType = ChatActionType.ShowtimesFound;
                    detectedData = TryDeserialize(content);
                    break;
                }
            }
        }

        return (detectedType, detectedData);
    }

    private static object? TryDeserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(json);
        }
        catch
        {
            return null;
        }
    }
}

