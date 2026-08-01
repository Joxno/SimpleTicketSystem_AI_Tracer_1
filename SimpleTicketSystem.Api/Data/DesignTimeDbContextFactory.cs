using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SimpleTicketSystem.Api.Data;

/// <summary>
/// Design-time factory for creating AppDbContext instances.
/// Required by EF Core CLI tools (dotnet ef migrations add) when DbContext is not registered in DI at design time.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] Args)
    {
        var t_OptionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        t_OptionsBuilder.UseSqlite("Data Source=AppData/simpleticket.db");

        return new AppDbContext(t_OptionsBuilder.Options);
    }
}
