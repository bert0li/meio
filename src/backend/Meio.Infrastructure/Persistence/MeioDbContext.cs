using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Persistence;

/// <summary>MySQL context used by the Meio backend.</summary>
public sealed class MeioDbContext(DbContextOptions<MeioDbContext> options) : DbContext(options);
