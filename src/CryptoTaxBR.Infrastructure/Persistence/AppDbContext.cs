using Microsoft.EntityFrameworkCore;

namespace CryptoTaxBR.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}