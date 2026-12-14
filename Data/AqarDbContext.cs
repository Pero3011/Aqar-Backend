using Microsoft.EntityFrameworkCore;

public class AqarDbContext(DbContextOptions<AqarDbContext> options)
    : DbContext(options)
{
}