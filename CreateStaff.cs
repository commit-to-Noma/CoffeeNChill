using Azure.Data.Tables;
using BCrypt.Net;

var connectionString = "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;TableEndpoint=http://127.0.0.1:10002/devstoreaccount1;";

var client = new TableClient(connectionString, "Users");

await client.CreateIfNotExistsAsync();

var email = "teststaff@example.com";

var user = new TableEntity("Staff", email)
{
    ["PasswordHash"] = BCrypt.HashPassword("StaffPass123!"),
    ["FullName"] = "Test Staff",
    ["CreatedDate"] = DateTimeOffset.UtcNow
};

try
{
    await client.AddEntityAsync(user);
    Console.WriteLine("Staff account created successfully.");
}
catch (Azure.RequestFailedException ex) when (ex.Status == 409)
{
    Console.WriteLine("Staff account already exists.");
}
