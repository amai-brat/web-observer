using Microsoft.EntityFrameworkCore;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Контекст записи.
/// </summary>
public class WriteDbContext(DbContextOptions<WriteDbContext> options) : DbContextBase(options);
