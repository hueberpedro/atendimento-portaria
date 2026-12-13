using Microsoft.Data.Sqlite;

namespace AtendimentoPortaria;

/// <summary>Um atendimento registrado. Data em AAAA-MM-DD, horários em HH:MM.</summary>
public record Atend(long Id, string Data, string Inicio, string Fim, int DuracaoMin,
                    string Atendente, string Porteiro, string CriadoEm);

/// <summary>
/// Banco SQLite. Usa o MESMO esquema do app Python, então o arquivo atendimento.db
/// existente abre direto no programa novo.
/// </summary>
public sealed class Banco : IDisposable
{
    private readonly SqliteConnection _con;

    public Banco(string caminho)
    {
        _con = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = caminho }.ToString());
        _con.Open();

        Exec("""
            CREATE TABLE IF NOT EXISTS atendimentos (
                id INTEGER PRIMARY KEY AUTOINCREMENT,
                data TEXT NOT NULL,
                inicio TEXT NOT NULL,
                fim TEXT NOT NULL,
                duracao_min INTEGER NOT NULL,
                atendente TEXT NOT NULL,
                porteiro TEXT NOT NULL,
                criado_em TEXT NOT NULL DEFAULT (datetime('now','localtime'))
            )
            """);
        Exec("CREATE INDEX IF NOT EXISTS idx_atend_data ON atendimentos(data)");
        Exec("CREATE TABLE IF NOT EXISTS config (chave TEXT PRIMARY KEY, valor TEXT NOT NULL)");

        Exec("INSERT OR IGNORE INTO config (chave, valor) VALUES ('noturno_inicio', @v)", ("@v", Config.Padrao.NoturnoInicio));
        Exec("INSERT OR IGNORE INTO config (chave, valor) VALUES ('noturno_fim', @v)", ("@v", Config.Padrao.NoturnoFim));
        Exec("INSERT OR IGNORE INTO config (chave, valor) VALUES ('domingo_inicio', @v)", ("@v", Config.Padrao.DomingoInicio));
    }

    // ------------------------------------------------------------ configuração
    public Config LerConfig()
    {
        var d = new Dictionary<string, string>
        {
            ["noturno_inicio"] = Config.Padrao.NoturnoInicio,
            ["noturno_fim"] = Config.Padrao.NoturnoFim,
            ["domingo_inicio"] = Config.Padrao.DomingoInicio,
        };
        using var cmd = _con.CreateCommand();
        cmd.CommandText = "SELECT chave, valor FROM config";
        using var rd = cmd.ExecuteReader();
        while (rd.Read()) d[rd.GetString(0)] = rd.GetString(1);
        return new Config(d["noturno_inicio"], d["noturno_fim"], d["domingo_inicio"]);
    }

    public void SalvarConfig(Config c)
    {
        Exec("INSERT OR REPLACE INTO config (chave, valor) VALUES ('noturno_inicio', @v)", ("@v", c.NoturnoInicio));
        Exec("INSERT OR REPLACE INTO config (chave, valor) VALUES ('noturno_fim', @v)", ("@v", c.NoturnoFim));
        Exec("INSERT OR REPLACE INTO config (chave, valor) VALUES ('domingo_inicio', @v)", ("@v", c.DomingoInicio));
    }

    // ------------------------------------------------------------ atendimentos
    private const string Colunas = "id, data, inicio, fim, duracao_min, atendente, porteiro, criado_em";

    public void Inserir(string data, string inicio, string fim, int dur, string atendente, string porteiro) =>
        Exec("INSERT INTO atendimentos (data, inicio, fim, duracao_min, atendente, porteiro) " +
             "VALUES (@d, @i, @f, @u, @a, @p)",
             ("@d", data), ("@i", inicio), ("@f", fim), ("@u", dur), ("@a", atendente), ("@p", porteiro));

    public void Atualizar(long id, string data, string inicio, string fim, int dur, string atendente, string porteiro) =>
        Exec("UPDATE atendimentos SET data=@d, inicio=@i, fim=@f, duracao_min=@u, atendente=@a, porteiro=@p " +
             "WHERE id=@id",
             ("@d", data), ("@i", inicio), ("@f", fim), ("@u", dur), ("@a", atendente), ("@p", porteiro), ("@id", id));

    public void Excluir(long id) => Exec("DELETE FROM atendimentos WHERE id=@id", ("@id", id));

    public Atend Obter(long id) =>
        Ler($"SELECT {Colunas} FROM atendimentos WHERE id=@id", ("@id", id)).FirstOrDefault();

    public List<Atend> ListarMes(int ano, int mes)
    {
        var ini = new DateTime(ano, mes, 1).ToString("yyyy-MM-dd");
        var prox = new DateTime(ano, mes, 1).AddMonths(1).ToString("yyyy-MM-dd");
        return Ler($"SELECT {Colunas} FROM atendimentos WHERE data >= @ini AND data < @prox " +
                   "ORDER BY data, inicio, id",
                   ("@ini", ini), ("@prox", prox));
    }

    public List<Atend> ListarTodos() =>
        Ler($"SELECT {Colunas} FROM atendimentos ORDER BY data, inicio, id");

    /// <summary>Nomes já usados (para sugestão nas caixas). Coluna fixa, sem entrada do usuário.</summary>
    public List<string> Nomes(string coluna)
    {
        if (coluna != "atendente" && coluna != "porteiro") throw new ArgumentException("coluna inválida");
        using var cmd = _con.CreateCommand();
        cmd.CommandText = $"SELECT DISTINCT {coluna} FROM atendimentos WHERE {coluna} <> '' " +
                          $"ORDER BY {coluna} COLLATE NOCASE";
        using var rd = cmd.ExecuteReader();
        var lista = new List<string>();
        while (rd.Read()) lista.Add(rd.GetString(0));
        return lista;
    }

    // ------------------------------------------------------------ infra
    private void Exec(string sql, params (string Nome, object Valor)[] ps)
    {
        using var cmd = _con.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    private List<Atend> Ler(string sql, params (string Nome, object Valor)[] ps)
    {
        using var cmd = _con.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (n, v) in ps) cmd.Parameters.AddWithValue(n, v ?? DBNull.Value);
        using var rd = cmd.ExecuteReader();
        var lista = new List<Atend>();
        while (rd.Read())
            lista.Add(new Atend(rd.GetInt64(0), rd.GetString(1), rd.GetString(2), rd.GetString(3),
                                rd.GetInt32(4), rd.GetString(5), rd.GetString(6), rd.GetString(7)));
        return lista;
    }

    public void Dispose() => _con.Dispose();
}
