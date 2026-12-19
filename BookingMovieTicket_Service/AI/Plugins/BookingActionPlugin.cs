using BookingMovieTicket.Contracts.DTOs.Booking.Request;
using BookingMovieTicket.Contracts.Enums;
using BookingMovieTicket_Service.Booking;
using BookingMovieTicket_Service.Showtime;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI.Plugins;

/// <summary>
/// Plugin dành cho AI thực hiện hành động kiểm tra ghế, giữ chỗ và tạo thanh toán VietQR PayOS
/// </summary>
public class BookingActionPlugin
{
    private readonly IShowtimeService _showtimeService;
    private readonly IBookingService _bookingService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<BookingActionPlugin> _logger;

    public BookingActionPlugin(
        IShowtimeService showtimeService,
        IBookingService bookingService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<BookingActionPlugin> logger)
    {
        _showtimeService = showtimeService;
        _bookingService = bookingService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    [KernelFunction, Description("Kiểm tra sơ đồ ghế của một suất chiếu và gợi ý các ghế còn trống đẹp nhất")]
    public async Task<string> CheckAvailableSeatsAndRecommendAsync(
        [Description("Mã định danh của suất chiếu (ShowtimeId) dạng Guid")] string showtimeId,
        [Description("Số lượng ghế cần tìm (ví dụ: 1, 2, 4)")] int seatCount = 2,
        [Description("Loại ghế mong muốn nếu khách có yêu cầu: 'VIP', 'Standard' hoặc 'Couple'")] string? preferredType = null)
    {
        try
        {
            if (!Guid.TryParse(showtimeId, out var showtimeGuid))
            {
                return "Mã suất chiếu (ShowtimeId) không đúng định dạng.";
            }

            var currentUserId = GetCurrentUserId();
            var seatMapResult = await _showtimeService.GetSeatMapByShowtimeIdAsync(showtimeGuid, currentUserId);
            if (!seatMapResult.Success || seatMapResult.Data == null)
            {
                return "Không tìm thấy thông tin sơ đồ ghế cho suất chiếu này.";
            }

            var map = seatMapResult.Data;
            var availableSeats = map.Seats.Where(s => s.Status == (short)SeatStatus.Available).ToList();

            if (availableSeats.Count == 0)
            {
                return "Rất tiếc, suất chiếu này hiện tại đã hết sạch ghế trống.";
            }

            var candidatePool = availableSeats;
            if (!string.IsNullOrWhiteSpace(preferredType))
            {
                var filtered = candidatePool.Where(s => s.SeatTypeName.Contains(preferredType, StringComparison.OrdinalIgnoreCase)).ToList();
                if (filtered.Count >= seatCount)
                {
                    candidatePool = filtered;
                }
            }

            var recommendedSeats = new List<BookingMovieTicket.Contracts.DTOs.Showtime.Response.SeatDto>();
            var groupedByRow = candidatePool.GroupBy(s => s.RowLabel).OrderByDescending(g => g.Key); 

            foreach (var rowGroup in groupedByRow)
            {
                var orderedRow = rowGroup.OrderBy(s => s.Number).ToList();
                for (int i = 0; i <= orderedRow.Count - seatCount; i++)
                {
                    bool isConsecutive = true;
                    for (int j = 0; j < seatCount - 1; j++)
                    {
                        if (orderedRow[i + j + 1].Number != orderedRow[i + j].Number + 1)
                        {
                            isConsecutive = false;
                            break;
                        }
                    }

                    if (isConsecutive)
                    {
                        recommendedSeats = orderedRow.Skip(i).Take(seatCount).ToList();
                        break;
                    }
                }

                if (recommendedSeats.Count == seatCount) break;
            }

            if (recommendedSeats.Count < seatCount)
            {
                recommendedSeats = candidatePool.Take(seatCount).ToList();
            }

            var responseObj = new
            {
                MovieTitle = map.EventTitle,
                VenueName = map.VenueName,
                StartTime = map.StartTime.ToString("HH:mm - dd/MM/yyyy"),
                TotalAvailable = availableSeats.Count,
                RecommendedSeats = recommendedSeats.Select(s => new
                {
                    SeatId = s.SeatId,
                    SeatCode = s.SeatCode,
                    SeatType = s.SeatTypeName,
                    Price = s.Price
                }).ToList(),
                Summary = $"Suất chiếu còn {availableSeats.Count} ghế trống. Đã gợi ý {recommendedSeats.Count} ghế: {string.Join(", ", recommendedSeats.Select(s => s.SeatCode))}."
            };

            return JsonSerializer.Serialize(responseObj);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi kiểm tra sơ đồ ghế trong BookingActionPlugin.");
            return "Đã xảy ra lỗi khi kiểm tra ghế trống.";
        }
    }

    [KernelFunction, Description("Thực hiện giữ ghế trong 5 phút và tạo link thanh toán VietQR PayOS cho khách hàng")]
    public async Task<string> HoldSeatsAndCreatePaymentAsync(
        [Description("Mã định danh của suất chiếu (ShowtimeId) dạng Guid")] string showtimeId,
        [Description("Danh sách mã ghế (ví dụ: 'F5, F6' hoặc mã SeatId Guid)")] string seatIdentifiers)
    {
        try
        {
            if (!Guid.TryParse(showtimeId, out var showtimeGuid))
            {
                return "Mã suất chiếu (ShowtimeId) không đúng định dạng Guid.";
            }

            var userId = GetCurrentUserId() ?? Guid.Parse("00000000-0000-0000-0000-000000000001");

            var seatMapResult = await _showtimeService.GetSeatMapByShowtimeIdAsync(showtimeGuid, userId);
            if (!seatMapResult.Success || seatMapResult.Data == null)
            {
                return "Không tìm thấy sơ đồ ghế cho suất chiếu này.";
            }

            var rawTokens = seatIdentifiers.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                           .Select(t => t.Trim().ToUpperInvariant())
                                           .Distinct()
                                           .ToList();

            var resolvedSeatIds = new List<Guid>();
            foreach (var token in rawTokens)
            {
                if (Guid.TryParse(token, out var directGuid))
                {
                    resolvedSeatIds.Add(directGuid);
                }
                else
                {
                    var matchedSeat = seatMapResult.Data.Seats.FirstOrDefault(s =>
                        string.Equals(s.SeatCode, token, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals($"{s.RowLabel}{s.Number}", token, StringComparison.OrdinalIgnoreCase));

                    if (matchedSeat != null)
                    {
                        resolvedSeatIds.Add(matchedSeat.SeatId);
                    }
                }
            }

            if (resolvedSeatIds.Count == 0)
            {
                return $"Không thể xác định được ghế nào từ thông tin '{seatIdentifiers}'. Vui lòng chỉ định rõ tên ghế như F5, F6.";
            }

            var holdRequest = new HoldSeatsRequest
            {
                ShowtimeId = showtimeGuid,
                SeatIds = resolvedSeatIds
            };

            var holdResult = await _bookingService.HoldSeatsAsync(userId, holdRequest);
            if (!holdResult.Success)
            {
                return $"Không thể giữ ghế: {holdResult.Message}";
            }

            var checkoutRequest = new CheckoutRequest
            {
                ShowtimeId = showtimeGuid,
                SeatIds = resolvedSeatIds,
                PaymentMethod = PaymentMethod.EWallet
            };

            var checkoutResult = await _bookingService.CheckoutAsync(userId, checkoutRequest);
            if (!checkoutResult.Success || checkoutResult.Data == null)
            {
                return $"Giữ ghế thành công nhưng tạo thanh toán thất bại: {checkoutResult.Message}";
            }

            var data = checkoutResult.Data;
            var paymentPayload = new
            {
                BookingId = data.BookingId,
                OrderCode = data.OrderCode,
                TotalAmount = data.TotalAmount,
                SeatCodes = data.SeatCodes,
                CheckoutUrl = data.CheckoutUrl,
                QrCode = data.QrCode,
                Instructions = $"Đã giữ ghế {string.Join(", ", data.SeatCodes)} thành công! Tổng tiền: {data.TotalAmount:N0} VNĐ. Quý khách vui lòng quét mã QR hoặc truy cập link sau để thanh toán: {data.CheckoutUrl}"
            };

            return JsonSerializer.Serialize(paymentPayload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi giữ ghế và tạo thanh toán trong BookingActionPlugin.");
            return "Đã xảy ra lỗi trong quá trình giữ ghế và tạo thanh toán.";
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
