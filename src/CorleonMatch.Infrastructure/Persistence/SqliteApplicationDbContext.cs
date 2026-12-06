using CorleonMatch.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace CorleonMatch.Infrastructure.Persistence;

public sealed class SqliteApplicationDbContext(DbContextOptions<SqliteApplicationDbContext> options)
    : ApplicationDbContext(options);
