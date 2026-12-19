using BookingMovieTicket.Contracts.Enums;
using BookingMovieTicket_Service.Booking;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using System;
using System.ComponentModel;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI.Plugins;

/// <summary>
/// Plugin dành cho AI hỗ trợ khách hàng sau khi mua vé (tra cứu lịch sử vé, mã QR soát vé)
/// </summary>
public class CustomerSupportPlugin
{
    private readonly IBookingService _bookingService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<CustomerSupportPlugin> _logger;

    public CustomerSupportPlugin(
        IBookingService bookingService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<CustomerSupportPlugin> logger)
    {
        _bookingService = bookingService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    [KernelFunction, Description("Tra cứu danh sách các vé xem phim đã đặt hoặc đã thanh toán của người dùng hiện tại")]
    public async Task<string> GetMyPurchasedTicketsAsync()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == null)
            {
                return "Bạn cần đăng nhập tài khoản thì tôi mới có thể kiểm tra danh sách vé của bạn được nhé.";
            }

            var result = await _bookingService.GetMyBookingsAsync(userId.Value);
            if (!result.Success || result.Data == null || result.Data.Count == 0)
            {
                return "Bạn chưa có đơn đặt vé nào trong hệ thống.";
            }

            var simplifiedList = result.Data.Select(b => new
            {
                BookingId = b.Id,
                MovieTitle = b.EventTitle,
                VenueName = b.VenueName,
                RoomName = b.SeatMapName,
                Showtime = b.StartTime.ToString("HH:mm - dd/MM/yyyy"),
                Seats = string.Join(", ", b.SeatCodes),
                TotalAmount = $"{b.TotalAmount:N0} VNĐ",
                Status = b.StatusName,
                TicketQrCode = b.QrCode,
                CreatedAt = b.CreatedAt.ToString("HH:mm - dd/MM/yyyy")
            }).ToList();

            return JsonSerializer.Serialize(simplifiedList);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tra cứu vé người dùng trong CustomerSupportPlugin.");
            return "Đã xảy ra lỗi khi kiểm tra thông tin vé của bạn.";
        }
    }

    private Guid? GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user == null) return null;

        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? user.FindFirst("sub")?.Value
                    ?? user.FindFirst("userId")?.Value;

        if (!string.IsNullOrEmpty(claim) && Guid.TryParse(claim, out var guid))
        {
            return guid;
        }

        return null;
    }
}

