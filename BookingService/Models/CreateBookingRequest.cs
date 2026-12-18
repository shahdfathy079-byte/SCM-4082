
namespace BookingService.Models;

public class CreateBookingRequest
{
    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public string CustomerName { get; set; } = string.Empty;
}
