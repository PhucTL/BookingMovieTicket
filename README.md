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

## Hướng dẫn cài đặt & sử dụng

### 1. Clone dự án

```bash
git clone https://github.com/PhucTL/BookingMovieTicket.git
cd BookingMovieTicket
```

### 2. Cấu hình môi trường (Secrets)

File `BookingMovieTicket_API/appsettings.json` chỉ chứa các giá trị mẫu. Để chạy local an toàn mà không commit lộ thông tin nhạy cảm, hãy tạo file **`BookingMovieTicket_API/appsettings.Development.json`** (đã được ignore trong `.gitignore`):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=BookingMovieTicketSystemDb;Username=postgres;Password=YOUR_DB_PASSWORD",
    "Redis": "localhost:6379"
  },
  "Redis": {
    "ConnectionString": "localhost:6379"
  },
  "Jwt": {
    "Key": "YOUR_STRONG_SECRET_KEY_AT_LEAST_32_CHARS",
    "Issuer": "BookingMovieTicketAPI",
    "Audience": "BookingMovieTicketClient",
    "ExpireMinutes": 60
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "SenderName": "Booking Movie Ticket",
    "SenderEmail": "your-email@gmail.com",
    "AppPassword": "your-gmail-app-password"
  },
  "PayOS": {
    "ClientId": "YOUR_PAYOS_CLIENT_ID",
    "ApiKey": "YOUR_PAYOS_API_KEY",
    "ChecksumKey": "YOUR_PAYOS_CHECKSUM_KEY",
    "ReturnUrl": "https://localhost:7214/swagger",
    "CancelUrl": "https://localhost:7214/swagger"
  },
  "GeminiAI": {
    "ApiKey": "YOUR_GEMINI_API_KEY",
    "ModelId": "gemini-2.0-flash",
    "Endpoint": "https://generativelanguage.googleapis.com/v1beta/openai/"
  }
}
```

> **Mẹo:** Bạn cũng có thể dùng **.NET User Secrets** thay cho `appsettings.Development.json`:
> ```bash
> dotnet user-secrets init --project BookingMovieTicket_API
> dotnet user-secrets set "GeminiAI:ApiKey" "YOUR_GEMINI_API_KEY" --project BookingMovieTicket_API
> ```

### 3. Khởi động PostgreSQL và Redis

- Đảm bảo PostgreSQL đã có database `BookingMovieTicketSystemDb` cùng schema tương ứng với các entity trong `BookingMovieTicket_Repository/Entities` (Hangfire sẽ tự động khởi tạo các bảng của nó trong PostgreSQL khi ứng dụng chạy lần đầu).
- Đảm bảo Redis đang chạy trên `localhost:6379` (ví dụ qua Docker: `docker run -d -p 6379:6379 redis`).

### 4. Restore, Build và Chạy ứng dụng

```bash
dotnet restore
dotnet build
dotnet run --project BookingMovieTicket_API
```

Hoặc mở file solution trong **Visual Studio** và nhấn **F5** (profile `https` hoặc `http`).

### 5. Truy cập các giao diện công cụ

Sau khi chạy ở môi trường `Development`:
- **Swagger UI:** `https://localhost:7214/swagger` (hoặc `http://localhost:5269/swagger`)
- **Hangfire Dashboard:** `https://localhost:7214/hangfire`

Để gọi các API yêu cầu xác thực trên Swagger:
1. Gọi `POST /api/Auth/login` để lấy JWT token.
2. Nhấn nút **Authorize** ở góc trên bên phải Swagger UI và dán chuỗi token vào.

---

## Tổng quan API & SignalR Hubs

### REST API Endpoints

| Nhóm | Route gốc | Một số endpoint tiêu biểu |
| :--- | :--- | :--- |
| **Auth** | `/api/Auth` | `POST register`, `POST verify-otp`, `POST login`, `POST google-login`, `GET profile`, `POST forgot-password`, `POST reset-password`, `POST change-password`, `POST logout` |
| **Events** | `/api/events` | `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}` |
| **Venues** | `/api/venues` | `GET /`, `GET /{id}`, `POST /`, `PUT /{id}`, `DELETE /{id}` |
| **SeatMaps & Seats** | `/api/seatmaps`, `/api/seats` | `GET /api/seatmaps/{id}`, `POST /api/seatmaps`, `POST /api/seatmaps/{id}/seats/bulk`, `PUT /api/seats/{id}` |
| **Showtimes** | `/api/showtimes` | `GET /`, `GET /{id}`, `GET /{id}/seats`, `POST /`, `PUT /{id}`, `DELETE /{id}` |
| **Bookings** | `/api/bookings` | `POST hold-seats`, `POST release-seats`, `POST checkout`, `POST payos-webhook`, `POST {id}/sync-payos`, `GET my-bookings`, `GET {id}`, `POST check-in` |
| **AI Chat** | `/api/chat` | `POST /`, `GET sessions/{sessionId}`, `DELETE sessions/{sessionId}` |

### SignalR Hubs (Real-time)

> Khi kết nối SignalR có xác thực JWT, truyền token qua query string: `?access_token=<JWT_TOKEN>`.

1. **SeatHub — `/hubs/seats`**
   - **Client gọi lên Server:**
     - `JoinShowtimeGroup(string showtimeId)`: tham gia theo dõi trạng thái ghế của suất chiếu.
     - `LeaveShowtimeGroup(string showtimeId)`: rời nhóm suất chiếu.
   - **Server gửi về Client:**
     - `OnSeatsStatusChanged(SeatRealtimeUpdateDto)`: phát real-time khi ghế thay đổi trạng thái (`HELD`, `RELEASED`, `BOOKED`).

2. **ChatHub — `/hubs/chat`**
   - **Client gọi lên Server:**
     - `SendMessage(ChatRequest request)`: gửi tin nhắn đến trợ lý AI.
   - **Server gửi về Client:**
     - `ReceiveChunk(string chunk)`: nhận từng đoạn phản hồi streaming từ Gemini AI.
     - `ChatComplete({ sessionId, actionType, actionData })`: báo hoàn tất phản hồi kèm action (nếu AI thực hiện thao tác đặt vé/tra cứu).
     - `ReceiveError(string message)`: thông báo khi xảy ra lỗi.