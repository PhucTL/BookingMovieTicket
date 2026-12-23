# BookingMovieTicket — Hệ thống Đặt Vé Xem Phim & Sự Kiện

Backend Web API cho hệ thống đặt vé xem phim/sự kiện trực tuyến được xây dựng trên **.NET 10**, hỗ trợ giữ ghế theo thời gian thực (**SignalR + Redis Backplane**), thanh toán **PayOS VietQR**, tự động giải phóng ghế quá hạn bằng **Hangfire**, và tích hợp **Trợ lý AI đặt vé (Gemini AI + Microsoft Semantic Kernel)**.

---

## Tính năng chính

- **Xác thực & Phân quyền (Authentication & Authorization)**
  - Đăng ký tài khoản kèm xác thực **OTP qua Email** (MailKit / SMTP).
  - Đăng nhập truyền thống (BCrypt + JWT Bearer), đăng nhập bằng **Google**, quên mật khẩu & đổi mật khẩu.
  - Quản lý phiên đăng nhập **1 thiết bị tại một thời điểm** bằng Redis (`jti` session validation).
  - Phân quyền theo vai trò (`UserOnly`, `StaffOnly`).
- **Quản lý Rạp, Phim/Sự kiện, Sơ đồ ghế & Suất chiếu**
  - CRUD cho Địa điểm/Rạp (`Venues`), Phim/Sự kiện (`Events`), Suất chiếu (`Showtimes`).
  - Tạo sơ đồ phòng chiếu (`SeatMaps`), sinh hàng loạt ghế (`bulk`), và cập nhật loại ghế (`Seats`).
- **Đặt vé & Giữ ghế Real-time**
  - Giữ ghế tạm thời (`hold-seats`), nhả ghế (`release-seats`), đồng bộ trạng thái ghế tức thì (`HELD`, `RELEASED`, `BOOKED`) cho toàn bộ người xem trong cùng suất chiếu qua **SignalR** (scale-out bằng **Redis Backplane**).
  - Tự động quét và giải phóng ghế giữ hết hạn mỗi phút bằng **Hangfire Recurring Job** (`release-expired-seats`).
- **Thanh toán PayOS & Quản lý vé**
  - Tạo link thanh toán / mã VietQR qua **PayOS**, nhận **Webhook** tự động cập nhật trạng thái đơn và hỗ trợ đồng bộ thủ công (`sync-payos`).
  - Xem lịch sử đặt vé, chi tiết vé và **Check-in vé** tại rạp.
- **Trợ lý AI đặt vé (AI Booking Assistant)**
  - Tích hợp **Microsoft Semantic Kernel** kết nối **Gemini AI** với 3 plugin chuyên biệt:
    - `MovieAdvisorPlugin`: tư vấn phim, sự kiện và lịch chiếu.
    - `BookingActionPlugin`: hỗ trợ tìm suất chiếu, giữ ghế và tạo phiên đặt vé.
    - `CustomerSupportPlugin`: tra cứu thông tin đơn hàng và hỗ trợ khách hàng.
  - Lưu lịch sử hội thoại theo phiên trên **Redis** (`ChatSessionService`).
  - Hỗ trợ cả **REST API** (`/api/chat`) và **Streaming từng token qua SignalR** (`/hubs/chat`).

---

## Kiến trúc dự án

Solution được tổ chức theo kiến trúc phân lớp (N-Tier Architecture) gồm 4 project:

```text
BookingMovieTicket/
├── BookingMovieTicket_API/          # Presentation Layer: Controllers, SignalR Hubs, Filters, Program.cs
│   ├── Controllers/                 # Auth, Booking, Chat, Events, SeatMaps, Seats, Showtime, Venues
│   ├── Hubs/                        # SeatHub (/hubs/seats), ChatHub (/hubs/chat), SeatNotificationService
│   ├── Filters/                     # HangfireAuthorizationFilter
│   └── appsettings.json             # File cấu hình mẫu (không chứa secrets)
├── BookingMovieTicket_Service/      # Business Logic Layer
│   ├── AI/                          # AIChatService, ChatSessionService & Semantic Kernel Plugins
│   ├── Authentication/              # AuthenService, EmailService, JwtService, OtpService
│   ├── BackgroundJobs/              # SeatExpirationJob (Hangfire)
│   ├── Booking/                     # BookingService
│   ├── Event/                       # EventService
│   ├── Payment/                     # PayOSService
│   ├── Realtime/                    # ISeatNotificationService
│   ├── Redis/                       # RedisService
│   ├── SeatMap/                     # SeatMapService
│   ├── Showtime/                    # ShowtimeService
│   └── Venue/                       # VenueService
├── BookingMovieTicket_Repository/   # Data Access Layer (Repository Pattern & Unit of Work)
│   ├── DBContext/                   # BookingMovieTicketSystemDbContext (EF Core / PostgreSQL)
│   ├── Entities/                    # User, Venue, Event, SeatMap, Seat, Showtime, ShowtimeSeat, Booking, Payment...
│   ├── Interfaces/                  # IUnitOfWork & Repository interfaces
│   └── Repositories/                # GenericRepository & concrete repositories
└── BookingMovieTicket.Contracts/    # Shared Contracts: DTOs (Request/Response), Enums, Constants, ApiResponse
```

---

## Công nghệ sử dụng

| Nhóm | Công nghệ / Thư viện | Phiên bản chính |
| :--- | :--- | :--- |
| **Framework** | .NET / ASP.NET Core Web API | `.NET 10` (`net10.0`) |
| **Cơ sở dữ liệu** | PostgreSQL, Entity Framework Core, Npgsql | `EF Core 10`, `Npgsql 10` |
| **Cache & Backplane** | Redis, StackExchange.Redis | `StackExchange.Redis 3.3.1` |
| **Real-time** | ASP.NET Core SignalR + Redis Backplane | `SignalR.StackExchangeRedis 10.0.16` |
| **Background Jobs** | Hangfire + PostgreSQL Storage | `Hangfire.AspNetCore 1.8.25`, `Hangfire.PostgreSql 1.21.1` |
| **AI Assistant** | Microsoft Semantic Kernel + Gemini AI (OpenAI-compatible endpoint) | `Microsoft.SemanticKernel 1.80.1` |
| **Thanh toán** | PayOS SDK | `payOS 2.1.0` |
| **Bảo mật & Auth** | JWT Bearer, BCrypt.Net-Next, System.IdentityModel.Tokens.Jwt | `JwtBearer 10`, `BCrypt 4.2.0` |
| **Email OTP** | MailKit (SMTP) | `MailKit 4.18.0` |
| **API Docs** | Swashbuckle (Swagger UI / OpenAPI) | `Swashbuckle.AspNetCore 10.2.3` |

---

## Yêu cầu hệ thống

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- **PostgreSQL** (mặc định `localhost:5432`)
- **Redis Server** (mặc định `localhost:6379`)
- *(Tùy chọn theo tính năng)*:
  - Tài khoản Gmail + App Password (để gửi Email OTP)
  - Tài khoản [PayOS](https://payos.vn/) (`ClientId`, `ApiKey`, `ChecksumKey`) để test thanh toán VietQR
  - **Gemini API Key** để sử dụng tính năng AI Chat

---