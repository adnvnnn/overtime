using Overtime.Data.Entities.Users;

namespace Overtime.Data.Entities.Catalog;

public enum ReviewStatus { Pending, Approved, Rejected }

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public int UserId { get; set; }
    public int Rating { get; set; }
    public ReviewStatus Status { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product? Product { get; set; }
    public User? User { get; set; }
}
