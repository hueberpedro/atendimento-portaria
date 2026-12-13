using System.Globalization;

namespace AtendimentoPortaria;

/// <summary>Configuração dos horários automáticos (mesmas chaves do banco antigo).</summary>
public record Config(string NoturnoInicio, string NoturnoFim, string DomingoInicio)
{
    public static Config Padrao => new("22:00", "06:00", "14:00");
}

/// <summary>Totais automáticos de um mês.</summary>
public record Auto(int Dias, int Domingos, int Noturno, int DomingoExtra, int TotalNoturno, int TotalDomingo);

/// <summary>Regras de horas e formatação — mesma lógica do app Python original.</summary>
public static class Calc
{
    public static readonly string[] Meses =
    {
        "Janeiro", "Fevereiro", "Março", "Abril", "Maio", "Junho",
        "Julho", "Agosto", "Setembro", "Outubro", "Novembro", "Dezembro"
    };

    public static readonly string[] DiasSemana =
        { "segunda", "terça", "quarta", "quinta", "sexta", "sábado", "domingo" };

    public static string FmtMin(int minutos) => $"{minutos / 60}:{minutos % 60:00}";

    public static string Hm(TimeSpan t) => $"{t.Hours:00}:{t.Minutes:00}";

    public static string FmtData(string iso) => Data(iso).ToString("dd/MM/yyyy");

    public static DateTime Data(string iso) =>
        DateTime.ParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Aceita 22:00, 22h, 22h30, 2200, 22.30 e devolve o horário.</summary>
    public static TimeSpan ParseHora(string txt)
    {
        var t = (txt ?? "").Trim().ToLowerInvariant().Replace('h', ':').Replace('.', ':');
        if (t.EndsWith(':')) t += "00";
        if (t.Length > 0 && !t.Contains(':') && t.All(char.IsDigit))
            t = t.Length <= 2 ? $"{int.Parse(t):00}:00" : $"{t[..^2]}:{t[^2..]}";

        var p = t.Split(':');
        if (p.Length != 2 || !int.TryParse(p[0], out var h) || !int.TryParse(p[1], out var m)
            || h < 0 || h > 23 || m < 0 || m > 59)
            throw new ArgumentException("Horário inválido. Use HH:MM (ex.: 23:15).");
        return new TimeSpan(h, m, 0);
    }

    public static DateTime ParseData(string txt)
    {
        foreach (var f in new[] { "dd/MM/yyyy", "dd/MM/yy" })
            if (DateTime.TryParseExact(txt.Trim(), f, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var d))
                return d.Date;
        throw new ArgumentException("Data inválida. Use dd/mm/aaaa.");
    }

    public static int MinutosDoDia(TimeSpan t) => (int)t.TotalMinutes;

    /// <summary>Duração entre dois horários; se o fim for menor, passou da meia-noite.</summary>
    public static int DuracaoMin(TimeSpan ini, TimeSpan fim) =>
        ((MinutosDoDia(fim) - MinutosDoDia(ini)) % 1440 + 1440) % 1440;

    public static bool EhDomingo(DateTime d) => d.DayOfWeek == DayOfWeek.Sunday;

    /// <summary>Horas automáticas do mês: todo dia 22:00–06:00; domingo acrescenta 14:00–22:00.</summary>
    public static Auto HorasAutomaticas(int ano, int mes, Config cfg)
    {
        var ni = ParseHora(cfg.NoturnoInicio);
        var nf = ParseHora(cfg.NoturnoFim);
        var di = ParseHora(cfg.DomingoInicio);
        int noturno = DuracaoMin(ni, nf);
        int domingoExtra = DuracaoMin(di, ni);
        int dias = DateTime.DaysInMonth(ano, mes);
        int domingos = 0;
        for (int d = 1; d <= dias; d++)
            if (EhDomingo(new DateTime(ano, mes, d))) domingos++;
        return new Auto(dias, domingos, noturno, domingoExtra, dias * noturno, domingos * domingoExtra);
    }

    /// <summary>
    /// Minutos do chamado que caem FORA das janelas automáticas (já contabilizadas
    /// nas horas automáticas, então não podem ser somadas de novo).
    /// </summary>
    public static int MinutosForaJanela(DateTime data, string inicio, string fim, Config cfg)
    {
        var iniT = ParseHora(inicio);
        var fimT = ParseHora(fim);
        int dur = DuracaoMin(iniT, fimT);
        var ni = ParseHora(cfg.NoturnoInicio);
        var nf = ParseHora(cfg.NoturnoFim);
        var di = ParseHora(cfg.DomingoInicio);

        var s = data.Date + iniT;
        var e = s.AddMinutes(dur);
        double dentro = 0;
        for (int delta = -1; delta <= 1; delta++)
        {
            var d = data.Date.AddDays(delta);
            var iniJanela = EhDomingo(d) ? di : ni;
            var jIni = d + iniJanela;
            var jFim = d.AddDays(1) + nf;
            var ov = (DateTimeMin(e, jFim) - DateTimeMax(s, jIni)).TotalMinutes;
            if (ov > 0) dentro += ov;
        }
        return (int)Math.Round(dur - dentro);
    }

    /// <summary>Minutos fora da janela para cada atendimento, por Id.</summary>
    public static Dictionary<long, int> ForaPorId(IEnumerable<Atend> rows, Config cfg) =>
        rows.ToDictionary(r => r.Id, r => MinutosForaJanela(Data(r.Data), r.Inicio, r.Fim, cfg));

    private static DateTime DateTimeMin(DateTime a, DateTime b) => a < b ? a : b;
    private static DateTime DateTimeMax(DateTime a, DateTime b) => a > b ? a : b;
}
