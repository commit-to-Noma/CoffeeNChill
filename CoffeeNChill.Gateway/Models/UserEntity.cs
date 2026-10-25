using Azure;
using Azure.Data.Tables;

public class UserEntity : ITableEntity
{
    // PartitionKey = Role ("Admin", "Staff", or "Customer")[cite: 1]
    public string PartitionKey { get; set; } = default!;

    // RowKey = User Email / Username[cite: 1]
    public string RowKey { get; set; } = default!;

    public string PasswordHash { get; set; } = default!; // Hashed via BCrypt[cite: 1]
    public string FullName { get; set; } = default!;     // String[cite: 1]
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow; // DateTime[cite: 1]

    public ETag ETag { get; set; } = ETag.All;
    public DateTimeOffset? Timestamp { get; set; }
}