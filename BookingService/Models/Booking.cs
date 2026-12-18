
namespace BookingService.Models;

public class Booking
{
    public string TransactionId { get; set; } = Guid.NewGuid().ToString();

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Confirmed";
}
