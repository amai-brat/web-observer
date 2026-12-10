using Microsoft.EntityFrameworkCore;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Контекст чтения.
/// </summary>
public class ReadDbContext(DbContextOptions<ReadDbContext> options) : DbContextBase(options);
