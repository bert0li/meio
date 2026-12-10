using Microsoft.EntityFrameworkCore;

namespace Meio.Infrastructure.Dados;

public static class ConfiguracaoBancoMeio
{
    public static void UsarMySqlMeio(this DbContextOptionsBuilder opcoes, string conexao, string assemblyMigracoes)
    {
        opcoes.UseMySQL(conexao, mysql => mysql.MigrationsAssembly(assemblyMigracoes));
    }
}
