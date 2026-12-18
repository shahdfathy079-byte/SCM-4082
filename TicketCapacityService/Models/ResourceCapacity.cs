
namespace TicketCapacityService.Models;

public class ResourceCapacity
{
    public string ResourceId { get; set; } = string.Empty;

    public int TotalCapacity { get; set; }

    public int AvailableSeats { get; set; }
}
