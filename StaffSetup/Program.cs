using Azure.Data.Tables;

const string connectionString =
    "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;TableEndpoint=http://azurite:10002/devstoreaccount1;";

var service = new TableServiceClient(connectionString);
var table = service.GetTableClient("Users");

await table.CreateIfNotExistsAsync();

var staff = new TableEntity("Staff", "teststaff@example.com")
{
    ["PasswordHash"] = BCrypt.Net.BCrypt.HashPassword("StaffPass123!"),
    ["FullName"] = "Test Staff",
    ["CreatedDate"] = DateTimeOffset.UtcNow
};

await table.UpsertEntityAsync(staff, TableUpdateMode.Replace);

var check = await table.GetEntityIfExistsAsync<TableEntity>(
    "Staff",
    "teststaff@example.com");

Console.WriteLine($"Staff account exists: {check.HasValue}");

if (check.HasValue)
{
    var hash = check.Value.GetString("PasswordHash") ?? "";
    Console.WriteLine($"Password matches: {BCrypt.Net.BCrypt.Verify("StaffPass123!", hash)}");
}

