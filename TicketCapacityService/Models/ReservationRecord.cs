
namespace TicketCapacityService.Models;

public class ReservationRecord
{
    public string TransactionId { get; set; } = string.Empty;

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public bool IsReleased { get; set; }
}
