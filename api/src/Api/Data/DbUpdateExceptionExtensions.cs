using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Data;

public static class DbUpdateExceptionExtensions
{
    // True when another request inserted a row with the same key first.
    public static bool IsUniqueViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
