using System.Text;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AtendimentoPortaria;

/// <summary>Exportações: backup CSV, planilha Excel e relatório PDF.</summary>
public static class Exportador
{
    public const string Titulo = "ATENDIMENTO DE PORTARIA";
    private const string CorDestaque = "#8B0000";
    private const string CorAzul = "#DDE8F5";
    private const string CorAmarelo = "#FFF2CC";

    // ------------------------------------------------------------------ CSV
    /// <summary>Backup de todos os atendimentos (separador ';', abre direto no Excel BR).</summary>
    public static void Csv(string caminho, IReadOnlyList<Atend> rows, Config cfg)
    {
        using var w = new StreamWriter(caminho, false, new UTF8Encoding(true));
        w.WriteLine(string.Join(";", "id", "data", "inicio", "fim", "total", "duracao_min",
                                "fora_da_janela", "atendente", "porteiro", "criado_em"));
        foreach (var r in rows)
        {
            int fora = Calc.MinutosForaJanela(Calc.Data(r.Data), r.Inicio, r.Fim, cfg);
            w.WriteLine(string.Join(";",
                r.Id, Calc.FmtData(r.Data), r.Inicio, r.Fim, Calc.FmtMin(r.DuracaoMin), r.DuracaoMin,
                Calc.FmtMin(fora), Campo(r.Atendente), Campo(r.Porteiro), r.CriadoEm));
        }
    }

    private static string Campo(string s) =>
        s.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    // ------------------------------------------------------------------ Excel
    public static void Excel(string caminho, int ano, int mes, Config cfg, IReadOnlyList<Atend> rows,
                             Auto auto, Dictionary<long, int> fora)
    {
        const string fmtH = "[h]:mm";
        var cinza = XLColor.FromHtml(CorAzul);

        using var wb = new XLWorkbook();

        // Aba 1: atendimentos
        var ws = wb.Worksheets.Add("Atendimentos");
        ws.Range("A1:G1").Merge();
        ws.Cell("A1").Value = $"DIÁRIO DE ATENDIMENTO  -  MÊS DE {Calc.Meses[mes - 1].ToUpper()} DE {ano}";
        ws.Cell("A1").Style.Font.Bold = true;
        ws.Cell("A1").Style.Font.FontSize = 13;
        ws.Cell("A1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        ws.Range("A2:G2").Merge();
        ws.Cell("A2").Value = Titulo;
        ws.Cell("A2").Style.Font.Bold = true;
        ws.Cell("A2").Style.Font.FontSize = 12;
        ws.Cell("A2").Style.Font.FontColor = XLColor.FromHtml(CorDestaque);
        ws.Cell("A2").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        string[] cab = { "DIA", "Início", "Fim", "Total", "Fora da janela", "Atend.", "PORTEIRO" };
        for (int c = 0; c < cab.Length; c++)
        {
            var cel = ws.Cell(4, c + 1);
            cel.Value = cab[c];
            cel.Style.Font.Bold = true;
            cel.Style.Fill.BackgroundColor = cinza;
            cel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        int linha = 5;
        foreach (var r in rows)
        {
            ws.Cell(linha, 1).Value = Calc.Data(r.Data);
            ws.Cell(linha, 1).Style.NumberFormat.Format = "dd/mm/yyyy";
            ws.Cell(linha, 2).Value = r.Inicio;
            ws.Cell(linha, 3).Value = r.Fim;
            ws.Cell(linha, 4).Value = r.DuracaoMin / 1440.0;
            ws.Cell(linha, 4).Style.NumberFormat.Format = fmtH;
            ws.Cell(linha, 5).Value = fora[r.Id] / 1440.0;
            ws.Cell(linha, 5).Style.NumberFormat.Format = fmtH;
            ws.Cell(linha, 6).Value = r.Atendente;
            ws.Cell(linha, 7).Value = r.Porteiro;
            linha++;
        }

        ws.Cell(linha + 1, 3).Value = "SUBTOTAL";
        ws.Cell(linha + 1, 3).Style.Font.Bold = true;
        int ultimo = Math.Max(linha - 1, 5);
        foreach (var col in new[] { "D", "E" })
        {
            int idx = col == "D" ? 4 : 5;
            var c = ws.Cell(linha + 1, idx);
            c.FormulaA1 = $"=SUM({col}5:{col}{ultimo})";
            c.Style.NumberFormat.Format = fmtH;
            c.Style.Font.Bold = true;
        }

        ws.Column(1).Width = 14; ws.Column(2).Width = 9; ws.Column(3).Width = 9;
        ws.Column(4).Width = 10; ws.Column(5).Width = 15; ws.Column(6).Width = 26; ws.Column(7).Width = 26;

        // Aba 2: resumo diário
        var ws2 = wb.Worksheets.Add("Resumo diário");
        string[] cab2 = { "DIA", "Dia da semana", "Horas automáticas", "Chamados fora da janela", "Total do dia" };
        for (int c = 0; c < cab2.Length; c++)
        {
            var cel = ws2.Cell(1, c + 1);
            cel.Value = cab2[c];
            cel.Style.Font.Bold = true;
            cel.Style.Fill.BackgroundColor = cinza;
            cel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }

        var porDia = SomaPorDia(rows, fora);
        int lin = 2;
        for (int d = 1; d <= auto.Dias; d++)
        {
            var dt = new DateTime(ano, mes, d);
            int a = auto.Noturno + (Calc.EhDomingo(dt) ? auto.DomingoExtra : 0);
            int cham = porDia.GetValueOrDefault(dt.ToString("yyyy-MM-dd"));
            ws2.Cell(lin, 1).Value = dt;
            ws2.Cell(lin, 1).Style.NumberFormat.Format = "dd/mm/yyyy";
            ws2.Cell(lin, 2).Value = Calc.DiasSemana[((int)dt.DayOfWeek + 6) % 7];
            ws2.Cell(lin, 3).Value = a / 1440.0;
            ws2.Cell(lin, 3).Style.NumberFormat.Format = fmtH;
            ws2.Cell(lin, 4).Value = cham / 1440.0;
            ws2.Cell(lin, 4).Style.NumberFormat.Format = fmtH;
            ws2.Cell(lin, 5).FormulaA1 = $"=C{lin}+D{lin}";
            ws2.Cell(lin, 5).Style.NumberFormat.Format = fmtH;
            lin++;
        }

        ws2.Cell(lin, 1).Value = "TOTAL HRS MÊS";
        ws2.Cell(lin, 1).Style.Font.Bold = true;
        foreach (var idx in new[] { 3, 4, 5 })
        {
            var col = ((char)('A' + idx - 1)).ToString();
            var cel = ws2.Cell(lin, idx);
            cel.FormulaA1 = $"=SUM({col}2:{col}{lin - 1})";
            cel.Style.NumberFormat.Format = fmtH;
            cel.Style.Font.Bold = true;
            cel.Style.Fill.BackgroundColor = cinza;
        }

        lin += 2;
        ws2.Cell(lin, 1).Value = $"Diário {cfg.NoturnoInicio}–{cfg.NoturnoFim} ({auto.Dias} dias)";
        ws2.Cell(lin, 3).Value = auto.TotalNoturno / 1440.0;
        ws2.Cell(lin, 3).Style.NumberFormat.Format = fmtH;
        ws2.Cell(lin + 1, 1).Value = $"Extra de domingo {cfg.DomingoInicio}–{cfg.NoturnoInicio} ({auto.Domingos} domingos)";
        ws2.Cell(lin + 1, 3).Value = auto.TotalDomingo / 1440.0;
        ws2.Cell(lin + 1, 3).Style.NumberFormat.Format = fmtH;

        ws2.Column(1).Width = 16; ws2.Column(2).Width = 16; ws2.Column(3).Width = 20;
        ws2.Column(4).Width = 24; ws2.Column(5).Width = 14;

        wb.SaveAs(caminho);
    }

    // ------------------------------------------------------------------ PDF
    public static void Pdf(string caminho, int ano, int mes, Config cfg, IReadOnlyList<Atend> rows,
                           Auto auto, Dictionary<long, int> fora)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        int totalAuto = auto.TotalNoturno + auto.TotalDomingo;
        int totalCham = fora.Values.Sum();
        int total = totalAuto + totalCham;
        var porDia = SomaPorDia(rows, fora);

        Document.Create(doc =>
        {
            doc.Page(p =>
            {
                p.Size(PageSizes.A4);
                p.Margin(15, Unit.Millimetre);
                p.DefaultTextStyle(x => x.FontSize(9));

                p.Content().Column(col =>
                {
                    col.Spacing(4);
                    col.Item().AlignCenter().Text(t => t.Span(Titulo).FontSize(17).Bold().FontColor(CorDestaque));
                    col.Item().AlignCenter().Text(t => t.Span(
                        $"DIÁRIO DE ATENDIMENTO – CONDOMÍNIO RESIDENCIAL – {Calc.Meses[mes - 1].ToUpper()} DE {ano}")
                        .FontSize(12).Bold());

                    col.Item().PaddingTop(8).Text(t => t.Span("Totais do mês").FontSize(10).Bold());
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(); c.ConstantColumn(110); });
                        void Linha(string desc, string val, bool destaque = false)
                        {
                            var bg = destaque ? CorAzul : null;
                            Celula(t.Cell(), desc, destaque, bg, alinhaEsq: true);
                            Celula(t.Cell(), val, destaque, bg);
                        }
                        Linha($"Atendimento diário {cfg.NoturnoInicio}–{cfg.NoturnoFim} " +
                              $"({auto.Dias} dias × {Calc.FmtMin(auto.Noturno)})", Calc.FmtMin(auto.TotalNoturno));
                        Linha($"Extra de domingo {cfg.DomingoInicio}–{cfg.NoturnoInicio} " +
                              $"({auto.Domingos} domingos × {Calc.FmtMin(auto.DomingoExtra)})", Calc.FmtMin(auto.TotalDomingo));
                        Linha($"Chamados fora da janela automática ({rows.Count} atendimentos registrados)",
                              Calc.FmtMin(totalCham));
                        Linha("TOTAL DE HORAS DO MÊS", Calc.FmtMin(total), destaque: true);
                    });

                    col.Item().PaddingTop(8).Text(t => t.Span("Atendimentos registrados").FontSize(10).Bold());
                    if (rows.Count > 0)
                    {
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(22); c.RelativeColumn(16); c.RelativeColumn(16);
                                c.RelativeColumn(16); c.RelativeColumn(26); c.RelativeColumn(42); c.RelativeColumn(42);
                            });
                            t.Header(hd =>
                            {
                                foreach (var h in new[] { "Dia", "Início", "Fim", "Total", "Fora da janela", "Atendente", "Porteiro" })
                                    Celula(hd.Cell(), h, true, CorDestaque, "#FFFFFF");
                            });
                            foreach (var r in rows)
                            {
                                Celula(t.Cell(), Calc.FmtData(r.Data));
                                Celula(t.Cell(), r.Inicio);
                                Celula(t.Cell(), r.Fim);
                                Celula(t.Cell(), Calc.FmtMin(r.DuracaoMin));
                                Celula(t.Cell(), Calc.FmtMin(fora[r.Id]));
                                Celula(t.Cell(), r.Atendente, alinhaEsq: true);
                                Celula(t.Cell(), r.Porteiro, alinhaEsq: true);
                            }
                        });
                    }
                    else
                    {
                        col.Item().Text("Nenhum atendimento registrado neste mês.");
                    }

                    col.Item().PaddingTop(8).Text(t => t.Span("Resumo diário").FontSize(10).Bold());
                    col.Item().Table(t =>
                    {
                        t.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(28); c.RelativeColumn(32); c.RelativeColumn(40);
                            c.RelativeColumn(44); c.RelativeColumn(36);
                        });
                        t.Header(hd =>
                        {
                            foreach (var h in new[] { "Dia", "Dia da semana", "Horas automáticas", "Chamados fora da janela", "Total do dia" })
                                Celula(hd.Cell(), h, true, CorDestaque, "#FFFFFF");
                        });

                        for (int d = 1; d <= auto.Dias; d++)
                        {
                            var dt = new DateTime(ano, mes, d);
                            bool dom = Calc.EhDomingo(dt);
                            int a = auto.Noturno + (dom ? auto.DomingoExtra : 0);
                            int c = porDia.GetValueOrDefault(dt.ToString("yyyy-MM-dd"));
                            var bg = dom ? CorAmarelo : null;
                            Celula(t.Cell(), dt.ToString("dd/MM/yyyy"), bg: bg);
                            Celula(t.Cell(), Calc.DiasSemana[((int)dt.DayOfWeek + 6) % 7], bg: bg);
                            Celula(t.Cell(), Calc.FmtMin(a), bg: bg);
                            Celula(t.Cell(), Calc.FmtMin(c), bg: bg);
                            Celula(t.Cell(), Calc.FmtMin(a + c), bg: bg);
                        }
                        Celula(t.Cell(), "TOTAL", true, CorAzul);
                        Celula(t.Cell(), "", true, CorAzul);
                        Celula(t.Cell(), Calc.FmtMin(totalAuto), true, CorAzul);
                        Celula(t.Cell(), Calc.FmtMin(totalCham), true, CorAzul);
                        Celula(t.Cell(), Calc.FmtMin(total), true, CorAzul);
                    });
                });

                p.Footer().Row(r =>
                {
                    r.RelativeItem().Text(t => t.Span($"{Titulo} – gerado em {DateTime.Now:dd/MM/yyyy HH:mm}")
                        .FontSize(8).FontColor("#666666"));
                    r.RelativeItem().AlignRight().Text(t =>
                    {
                        t.Span("Página ").FontSize(8);
                        t.CurrentPageNumber().FontSize(8);
                    });
                });
            });
        }).GeneratePdf(caminho);
    }

    private static void Celula(IContainer c, string texto, bool negrito = false, string bg = null,
                               string cor = null, bool alinhaEsq = false)
    {
        var x = c.Border(0.4f).BorderColor("#999999").Padding(3);
        x = alinhaEsq ? x.AlignMiddle() : x.AlignCenter().AlignMiddle();
        if (bg != null) x = x.Background(bg);
        x.Text(t =>
        {
            var s = t.Span(texto).FontSize(8.5f);
            if (negrito) s.Bold();
            if (cor != null) s.FontColor(cor);
        });
    }

    private static Dictionary<string, int> SomaPorDia(IReadOnlyList<Atend> rows, Dictionary<long, int> fora)
    {
        var d = new Dictionary<string, int>();
        foreach (var r in rows)
            d[r.Data] = d.GetValueOrDefault(r.Data) + fora[r.Id];
        return d;
    }
}
