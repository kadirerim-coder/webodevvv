using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace VetKlinik.Data;

public class UygulamaDbContextFactory : IDesignTimeDbContextFactory<UygulamaDbContext>
{
    public UygulamaDbContext CreateDbContext(string[] args)
    {
        var yapilandirma = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .Build();

        var secenekler = new DbContextOptionsBuilder<UygulamaDbContext>();
        secenekler.UseSqlite(yapilandirma.GetConnectionString("Varsayilan"));
        return new UygulamaDbContext(secenekler.Options);
    }
}
