using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Shop.Api.Data;

public static class PostgresErrors
{
    public static bool IsUniqueViolation(this DbUpdateException exception, string indexName) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && postgres.ConstraintName == indexName;
}
