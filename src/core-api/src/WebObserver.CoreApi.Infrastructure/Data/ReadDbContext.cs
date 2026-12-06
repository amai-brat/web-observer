using Microsoft.EntityFrameworkCore;
using WebObserver.CoreApi.Core.Abstractions;

namespace WebObserver.CoreApi.Infrastructure.Data;

/// <summary>
/// Контекст чтения.
/// </summary>
public class ReadDbContext(DbContextOptions<ReadDbContext> options) : DbContextBase(options), IReadDbContext;
