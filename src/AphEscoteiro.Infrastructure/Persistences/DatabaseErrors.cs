using Npgsql;

namespace AphEscoteiro.Infrastructure.Persistences;

public static class DatabaseErrors
{
    /// <summary>Falha passageira de conexão com o banco, e não um erro de programação.</summary>
    public static bool IsUnavailable(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is NpgsqlException { IsTransient: true }) return true;
        return false;
    }
}
