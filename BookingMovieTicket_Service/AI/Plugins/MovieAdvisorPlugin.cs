using BookingMovieTicket_Service.Event;
using BookingMovieTicket_Service.Showtime;
using BookingMovieTicket_Service.Venue;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace BookingMovieTicket_Service.AI.Plugins;

/// <summary>
/// Plugin dành cho AI tư vấn phim, rạp chiếu và lịch chiếu (Movie Advisor)
/// </summary>
public class MovieAdvisorPlugin
{
    private readonly IEventService _eventService;
    private readonly IShowtimeService _showtimeService;
    private readonly IVenueService _venueService;
    private readonly ILogger<MovieAdvisorPlugin> _logger;

    public MovieAdvisorPlugin(
        IEventService eventService,
        IShowtimeService showtimeService,
        IVenueService venueService,
        ILogger<MovieAdvisorPlugin> logger)
    {
        _eventService = eventService;
        _showtimeService = showtimeService;
        _venueService = venueService;
        _logger = logger;
    }

    [KernelFunction, Description("Tìm kiếm danh sách phim đang chiếu theo từ khóa tên phim hoặc thể loại hoặc rạp chiếu")]
    public async Task<string> SearchMoviesAsync(
        [Description("Từ khóa tên phim hoặc thể loại (ví dụ: 'Mai', 'Doraemon', 'hành động', 'kinh dị'). Có thể để trống để xem tất cả phim.")] string? keyword = null,
        [Description("Tên rạp chiếu nếu người dùng có chỉ định (ví dụ: 'Sư Vạn Hạnh', 'CGV').")] string? venueName = null)
    {
        try
        {
            Guid? venueId = null;
            if (!string.IsNullOrWhiteSpace(venueName))
            {
                var venuesResult = await _venueService.GetAllVenuesAsync(venueName);
                if (venuesResult.Success && venuesResult.Data != null && venuesResult.Data.Count > 0)
                {
                    venueId = venuesResult.Data[0].Id;
                }
            }

            var eventsResult = await _eventService.GetAllEventsAsync(venueId, keyword);
            if (!eventsResult.Success || eventsResult.Data == null || eventsResult.Data.Count == 0)
            {
                return "Hiện tại không tìm thấy bộ phim nào phù hợp với yêu cầu của bạn.";
            }

            var simplifiedMovies = eventsResult.Data.Select(e => new
            {
                MovieId = e.Id,
                Title = e.Title,
                Description = e.Description,
                DurationMinutes = e.DurationMinutes,
                VenueName = e.VenueName,
                TotalShowtimes = e.TotalShowtimes
            }).ToList();

            return JsonSerializer.Serialize(simplifiedMovies);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tìm kiếm phim trong MovieAdvisorPlugin.");
            return "Đã xảy ra lỗi khi tra cứu danh sách phim.";
        }
    }

    [KernelFunction, Description("Tra cứu danh sách suất chiếu của phim theo ngày cụ thể")]
    public async Task<string> GetShowtimesAsync(
        [Description("Mã định danh của phim (MovieId / EventId) dạng Guid")] string? movieId = null,
        [Description("Ngày cần xem lịch chiếu định dạng YYYY-MM-DD (ví dụ: '2026-09-30'). Mặc định là hôm nay nếu khách không nói rõ ngày.")] string? date = null)
    {
        try
        {
            Guid? eventGuid = null;
            if (!string.IsNullOrWhiteSpace(movieId) && Guid.TryParse(movieId, out var parsedGuid))
            {
                eventGuid = parsedGuid;
            }

            DateTime? queryDate = null;
            if (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out var parsedDate))
            {
                queryDate = parsedDate;
            }
            else
            {
                queryDate = DateTime.Today;
            }

            var showtimesResult = await _showtimeService.GetShowtimesAsync(eventGuid, queryDate);
            if (!showtimesResult.Success || showtimesResult.Data == null || showtimesResult.Data.Count == 0)
            {
                return $"Không có suất chiếu nào được tìm thấy cho ngày {queryDate:dd/MM/yyyy}.";
            }

            var simplifiedShowtimes = showtimesResult.Data.Select(s => new
            {
                ShowtimeId = s.Id,
                MovieId = s.EventId,
                MovieTitle = s.EventTitle,
                VenueName = s.VenueName,
                SeatMapName = s.SeatMapName,
                StartTime = s.StartTime.ToString("HH:mm - dd/MM/yyyy"),
                EndTime = s.EndTime.ToString("HH:mm - dd/MM/yyyy"),
                StandardPrice = s.BasePriceStandard,
                VipPrice = s.BasePriceVip
            }).ToList();

            return JsonSerializer.Serialize(simplifiedShowtimes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi tra cứu suất chiếu trong MovieAdvisorPlugin.");
            return "Đã xảy ra lỗi khi tra cứu suất chiếu.";
        }
    }
}

