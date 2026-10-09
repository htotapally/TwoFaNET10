using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TwoFaNET10.Data;

/*
public class ApplicationDbContextFactory
    : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>();

        options.UseNpgsql(
            "Host=localhost;Port=5433;Database=TwoFaDb;Username=postgres;Password=1234"
            );

        return new ApplicationDbContext(options.Options);
    }
}*/