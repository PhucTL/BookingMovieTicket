namespace BookingMovieTicket.Contracts.Enums;

/// <summary>
/// Loại hành động hoặc dữ liệu tương tác kèm theo câu trả lời của AI Assistant
/// </summary>
public enum ChatActionType
{
    None = 0,
    ShowtimesFound = 1,
    SeatsSuggested = 2,
    PaymentReady = 3,
    TicketFound = 4,
    FaqAnswered = 5
}

