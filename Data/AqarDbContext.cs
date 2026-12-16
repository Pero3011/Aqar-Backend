using Aqar.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Aqar.API.Data;

public class AqarDbContext(DbContextOptions<AqarDbContext> options)
	: DbContext(options)
{
	public DbSet<User> Users => Set<User>();
	public DbSet<Property> Properties => Set<Property>();
	public DbSet<Review> Reviews => Set<Review>();
	public DbSet<Favorite> Favorites => Set<Favorite>();
	public DbSet<ViewingAppointment> Appointments => Set<ViewingAppointment>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.ApplyConfigurationsFromAssembly(
			typeof(AqarDbContext).Assembly
		);
	}
}