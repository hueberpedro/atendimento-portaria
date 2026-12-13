using System.Globalization;

namespace AtendimentoPortaria;

/// <summary>Tela principal: registro, lista do mês, resumo diário e exportações.</summary>
public class MainForm : Form
{
    private static readonly Color VermelhoDestaque = Color.FromArgb(139, 0, 0);
    private static readonly Color Amarelo = Color.FromArgb(255, 242, 204);
    private static readonly Color Azul = Color.FromArgb(221, 232, 245);

    private readonly Banco _db = new(Path.Combine(AppContext.BaseDirectory, "atendimento.db"));
    private long? _editandoId;

    private readonly ComboBox _cbMes = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly NumericUpDown _nudAno = new() { Minimum = 2000, Maximum = 2100, Width = 75 };

    private readonly Label[] _descTot = new Label[4];
    private readonly Label[] _valTot = new Label[4];

    private readonly TextBox _txtData = new() { Width = 100 };
    private readonly TextBox _txtIni = new() { Width = 70 };
    private readonly TextBox _txtFim = new() { Width = 70 };
    private readonly Label _lblTotForm = new() { Text = "—", AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
    private readonly ComboBox _cbAtend = new() { Width = 200 };
    private readonly ComboBox _cbPort = new() { Width = 200 };
    private readonly Button _btnSalvar = new() { Text = "Adicionar", Width = 130 };
    private readonly Button _btnExcluir = new() { Text = "Excluir", Width = 130, Enabled = false };

    private readonly ListView _lvAtend = new();
    private readonly ListView _lvDia = new();

    public MainForm()
    {
        Text = "Atendimento de Portaria – Diário de Atendimento";
        ClientSize = new Size(1040, 720);
        MinimumSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9f);

        var hoje = DateTime.Today;
        _cbMes.Items.AddRange(Calc.Meses);
        _cbMes.SelectedIndex = hoje.Month - 1;
        _nudAno.Value = hoje.Year;
        _cbMes.SelectedIndexChanged += (_, _) => Atualizar();
        _nudAno.ValueChanged += (_, _) => Atualizar();
        _txtData.Text = hoje.ToString("dd/MM/yyyy");

        // Ordem de Controls.Add importa no DockStyle: o último adicionado fica no topo.
        Controls.Add(MontarAbas());
        Controls.Add(MontarRegistro());
        Controls.Add(MontarTotais());
        Controls.Add(MontarBarraSuperior());
        Controls.Add(MontarCabecalho());

        _txtIni.TextChanged += (_, _) => AtualizaTotalForm();
        _txtFim.TextChanged += (_, _) => AtualizaTotalForm();

        Atualizar();
    }

    // ----------------------------------------------------------------- layout
    private Control MontarCabecalho()
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 8, 10, 0) };
        p.Controls.Add(new Label
        {
            Text = Exportador.Titulo,
            AutoSize = true,
            ForeColor = VermelhoDestaque,
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
        });
        p.Controls.Add(new Label
        {
            Text = "   Diário de Atendimento — condomínio residencial",
            AutoSize = true,
            Font = new Font("Segoe UI", 11f),
            Padding = new Padding(0, 4, 0, 0),
        });
        return p;
    }

    private Control MontarBarraSuperior()
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(10, 6, 10, 6) };
        p.Controls.Add(Rotulo("Mês:"));
        p.Controls.Add(_cbMes);
        p.Controls.Add(Rotulo("Ano:"));
        p.Controls.Add(_nudAno);
        p.Controls.Add(Botao("Configurar horários", (_, _) => Configurar()));
        p.Controls.Add(Botao("Backup CSV", (_, _) => BackupCsv()));
        p.Controls.Add(Botao("Exportar PDF", (_, _) => ExportarPdf()));
        p.Controls.Add(Botao("Exportar para Excel", (_, _) => ExportarExcel()));
        return p;
    }

    private Control MontarTotais()
    {
        var gb = new GroupBox { Text = "Totais do mês", Dock = DockStyle.Top, Height = 84, Padding = new Padding(8, 4, 8, 4) };
        var tl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 2 };
        for (int i = 0; i < 4; i++) tl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        for (int i = 0; i < 4; i++)
        {
            _descTot[i] = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            _valTot[i] = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                Text = "0:00",
            };
            tl.Controls.Add(_descTot[i], i, 0);
            tl.Controls.Add(_valTot[i], i, 1);
        }
        _valTot[3].Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _descTot[3].Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        gb.Controls.Add(tl);
        return gb;
    }

    private Control MontarRegistro()
    {
        var gb = new GroupBox { Text = "Registrar atendimento", Dock = DockStyle.Top, Height = 118, Padding = new Padding(8, 4, 8, 6) };
        var tl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 3 };
        for (int i = 0; i < 7; i++) tl.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        string[] rot = { "Data", "Início", "Fim", "Total", "Atendente", "Porteiro" };
        for (int i = 0; i < rot.Length; i++) tl.Controls.Add(Rotulo(rot[i]), i, 0);

        tl.Controls.Add(_txtData, 0, 1);
        tl.Controls.Add(_txtIni, 1, 1);
        tl.Controls.Add(_txtFim, 2, 1);
        tl.Controls.Add(_lblTotForm, 3, 1);
        tl.Controls.Add(_cbAtend, 4, 1);
        tl.Controls.Add(_cbPort, 5, 1);

        tl.Controls.Add(Botao("Hoje", (_, _) => _txtData.Text = DateTime.Today.ToString("dd/MM/yyyy")), 0, 2);
        tl.Controls.Add(Botao("Agora", (_, _) => _txtIni.Text = DateTime.Now.ToString("HH:mm")), 1, 2);
        tl.Controls.Add(Botao("Agora", (_, _) => _txtFim.Text = DateTime.Now.ToString("HH:mm")), 2, 2);

        var botoes = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Margin = new Padding(16, 0, 0, 0) };
        _btnSalvar.Click += (_, _) => Salvar();
        _btnExcluir.Click += (_, _) => Excluir();
        botoes.Controls.Add(_btnSalvar);
        botoes.Controls.Add(Botao("Novo / Limpar", (_, _) => Novo(), 130));
        botoes.Controls.Add(_btnExcluir);
        tl.Controls.Add(botoes, 6, 0);
        tl.SetRowSpan(botoes, 3);

        foreach (var c in new Control[] { _txtData, _txtIni, _txtFim, _cbAtend, _cbPort })
            c.KeyDown += (_, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                Salvar();
            };

        gb.Controls.Add(tl);
        return gb;
    }

    private Control MontarAbas()
    {
        var tabs = new TabControl { Dock = DockStyle.Fill };

        var p1 = new TabPage("Atendimentos do mês");
        ConfigurarLista(_lvAtend);
        _lvAtend.Columns.Add("Dia", 100, HorizontalAlignment.Center);
        _lvAtend.Columns.Add("Início", 80, HorizontalAlignment.Center);
        _lvAtend.Columns.Add("Fim", 80, HorizontalAlignment.Center);
        _lvAtend.Columns.Add("Total", 80, HorizontalAlignment.Center);
        _lvAtend.Columns.Add("Fora da janela", 110, HorizontalAlignment.Center);
        _lvAtend.Columns.Add("Atendente", 200, HorizontalAlignment.Left);
        _lvAtend.Columns.Add("Porteiro", 200, HorizontalAlignment.Left);
        _lvAtend.SelectedIndexChanged += (_, _) => CarregarSelecionado();
        _lvAtend.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) Excluir(); };
        p1.Controls.Add(_lvAtend);

        var p2 = new TabPage("Resumo diário");
        ConfigurarLista(_lvDia);
        _lvDia.Columns.Add("Dia", 100, HorizontalAlignment.Center);
        _lvDia.Columns.Add("Dia da semana", 130, HorizontalAlignment.Center);
        _lvDia.Columns.Add("Horas automáticas", 140, HorizontalAlignment.Center);
        _lvDia.Columns.Add("Chamados fora da janela", 170, HorizontalAlignment.Center);
        _lvDia.Columns.Add("Total do dia", 120, HorizontalAlignment.Center);
        _lvDia.Sorting = SortOrder.None;
        p2.Controls.Add(_lvDia);

        tabs.TabPages.Add(p1);
        tabs.TabPages.Add(p2);
        return tabs;
    }

    private static void ConfigurarLista(ListView lv)
    {
        lv.Dock = DockStyle.Fill;
        lv.View = View.Details;
        lv.FullRowSelect = true;
        lv.GridLines = true;
        lv.MultiSelect = false;
        lv.HideSelection = false;
        lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
    }

    private static Label Rotulo(string texto) => new() { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left, Padding = new Padding(0, 6, 0, 0) };

    private static Button Botao(string texto, EventHandler acao, int largura = 0)
    {
        var b = new Button { Text = texto, AutoSize = largura == 0, Margin = new Padding(6, 2, 0, 2) };
        if (largura > 0) b.Width = largura;
        b.Click += acao;
        return b;
    }

    // ------------------------------------------------------------- formulário
    private void AtualizaTotalForm()
    {
        try
        {
            int d = Calc.DuracaoMin(Calc.ParseHora(_txtIni.Text), Calc.ParseHora(_txtFim.Text));
            _lblTotForm.Text = d > 0 ? Calc.FmtMin(d) : "—";
        }
        catch (ArgumentException)
        {
            _lblTotForm.Text = "—";
        }
    }

    private (DateTime data, TimeSpan ini, TimeSpan fim, int dur, string atend, string port) LerForm()
    {
        var data = Calc.ParseData(_txtData.Text);
        var ini = Calc.ParseHora(_txtIni.Text);
        var fim = Calc.ParseHora(_txtFim.Text);
        if (ini == fim) throw new ArgumentException("Início e fim não podem ser iguais.");
        var atend = _cbAtend.Text.Trim();
        var port = _cbPort.Text.Trim();
        if (atend.Length == 0) throw new ArgumentException("Informe o atendente que recebeu o chamado.");
        if (port.Length == 0) throw new ArgumentException("Informe o porteiro que estava no momento.");
        return (data, ini, fim, Calc.DuracaoMin(ini, fim), atend, port);
    }

    private void Salvar()
    {
        try
        {
            var (data, ini, fim, dur, atend, port) = LerForm();
            var iso = data.ToString("yyyy-MM-dd");
            if (_editandoId is long id)
                _db.Atualizar(id, iso, Calc.Hm(ini), Calc.Hm(fim), dur, atend, port);
            else
                _db.Inserir(iso, Calc.Hm(ini), Calc.Hm(fim), dur, atend, port);

            // Mostra o mês do lançamento; a troca dispara Atualizar() pelos eventos.
            _cbMes.SelectedIndex = data.Month - 1;
            _nudAno.Value = data.Year;
            Novo();
            Atualizar();
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "Verifique os dados", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Excluir()
    {
        if (_editandoId is not long id) return;
        if (MessageBox.Show(this, "Excluir este atendimento?", "Excluir",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        _db.Excluir(id);
        Novo();
        Atualizar();
    }

    /// <summary>Volta ao modo "adicionar". Mantém data, atendente e porteiro para agilizar.</summary>
    private void Novo()
    {
        _editandoId = null;
        _txtIni.Clear();
        _txtFim.Clear();
        _btnSalvar.Text = "Adicionar";
        _btnExcluir.Enabled = false;
        foreach (ListViewItem it in _lvAtend.SelectedItems) it.Selected = false;
        _txtIni.Focus();
    }

    private void CarregarSelecionado()
    {
        if (_lvAtend.SelectedItems.Count == 0) return;
        var r = _db.Obter((long)_lvAtend.SelectedItems[0].Tag);
        if (r == null) return;
        _editandoId = r.Id;
        _txtData.Text = Calc.FmtData(r.Data);
        _txtIni.Text = r.Inicio;
        _txtFim.Text = r.Fim;
        _cbAtend.Text = r.Atendente;
        _cbPort.Text = r.Porteiro;
        _btnSalvar.Text = "Salvar alterações";
        _btnExcluir.Enabled = true;
    }

    // ------------------------------------------------------------- atualização
    private void Atualizar()
    {
        int ano = (int)_nudAno.Value;
        int mes = _cbMes.SelectedIndex + 1;
        var cfg = _db.LerConfig();
        var rows = _db.ListarMes(ano, mes);
        var auto = Calc.HorasAutomaticas(ano, mes, cfg);
        var fora = Calc.ForaPorId(rows, cfg);
        int totalChamados = fora.Values.Sum();
        int total = auto.TotalNoturno + auto.TotalDomingo + totalChamados;

        // Aba 1: lista do mês
        _lvAtend.BeginUpdate();
        _lvAtend.Items.Clear();
        foreach (var r in rows)
        {
            var it = new ListViewItem(new[]
            {
                Calc.FmtData(r.Data), r.Inicio, r.Fim, Calc.FmtMin(r.DuracaoMin),
                Calc.FmtMin(fora[r.Id]), r.Atendente, r.Porteiro,
            }) { Tag = r.Id };
            _lvAtend.Items.Add(it);
        }
        _lvAtend.EndUpdate();

        // Totais
        _descTot[0].Text = $"Diário {cfg.NoturnoInicio}–{cfg.NoturnoFim}\n({auto.Dias} dias × {Calc.FmtMin(auto.Noturno)})";
        _valTot[0].Text = Calc.FmtMin(auto.TotalNoturno);
        _descTot[1].Text = $"Extra de domingo {cfg.DomingoInicio}–{cfg.NoturnoInicio}\n({auto.Domingos} domingos × {Calc.FmtMin(auto.DomingoExtra)})";
        _valTot[1].Text = Calc.FmtMin(auto.TotalDomingo);
        _descTot[2].Text = $"Chamados fora da janela\n({rows.Count} atendimentos registrados)";
        _valTot[2].Text = Calc.FmtMin(totalChamados);
        _descTot[3].Text = "TOTAL DE HORAS DO MÊS";
        _valTot[3].Text = Calc.FmtMin(total);

        // Aba 2: resumo diário
        var porDia = new Dictionary<string, int>();
        foreach (var r in rows) porDia[r.Data] = porDia.GetValueOrDefault(r.Data) + fora[r.Id];

        _lvDia.BeginUpdate();
        _lvDia.Items.Clear();
        for (int d = 1; d <= auto.Dias; d++)
        {
            var dt = new DateTime(ano, mes, d);
            bool dom = Calc.EhDomingo(dt);
            int a = auto.Noturno + (dom ? auto.DomingoExtra : 0);
            int c = porDia.GetValueOrDefault(dt.ToString("yyyy-MM-dd"));
            var it = new ListViewItem(new[]
            {
                dt.ToString("dd/MM/yyyy"), Calc.DiasSemana[((int)dt.DayOfWeek + 6) % 7],
                Calc.FmtMin(a), Calc.FmtMin(c), Calc.FmtMin(a + c),
            });
            if (dom) it.BackColor = Amarelo;
            _lvDia.Items.Add(it);
        }
        var tot = new ListViewItem(new[]
        {
            "TOTAL", "", Calc.FmtMin(auto.TotalNoturno + auto.TotalDomingo),
            Calc.FmtMin(totalChamados), Calc.FmtMin(total),
        })
        { BackColor = Azul, Font = new Font(Font, FontStyle.Bold) };
        _lvDia.Items.Add(tot);
        _lvDia.EndUpdate();

        // Sugestões de nomes (mantém o que já foi digitado)
        PreencheCombo(_cbAtend, _db.Nomes("atendente"));
        PreencheCombo(_cbPort, _db.Nomes("porteiro"));
    }

    private static void PreencheCombo(ComboBox cb, List<string> nomes)
    {
        var texto = cb.Text;
        cb.Items.Clear();
        cb.Items.AddRange(nomes.ToArray());
        cb.Text = texto;
    }

    // ----------------------------------------------------------------- ações
    private void Configurar()
    {
        using var dlg = new ConfigForm(_db.LerConfig());
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        _db.SalvarConfig(dlg.Resultado);
        Atualizar();
    }

    private void BackupCsv()
    {
        using var sfd = new SaveFileDialog
        {
            Filter = "CSV (*.csv)|*.csv",
            DefaultExt = "csv",
            FileName = $"BKP_ATENDIMENTO_PORTARIA_{DateTime.Today:yyyy-MM-dd}.csv",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        var rows = _db.ListarTodos();
        try
        {
            Exportador.Csv(sfd.FileName, rows, _db.LerConfig());
            MessageBox.Show(this, $"Backup com {rows.Count} atendimentos salvo em:\n{sfd.FileName}", "Backup CSV");
        }
        catch (IOException)
        {
            MessageBox.Show(this, "Não foi possível salvar. Feche o arquivo no Excel e tente de novo.", "Backup CSV");
        }
    }

    private void ExportarPdf() => Exportar("PDF (*.pdf)|*.pdf", "pdf", "PDF", (caminho, ano, mes, cfg, rows, auto, fora) =>
        Exportador.Pdf(caminho, ano, mes, cfg, rows, auto, fora));

    private void ExportarExcel() => Exportar("Excel (*.xlsx)|*.xlsx", "xlsx", "Exportar para Excel", (caminho, ano, mes, cfg, rows, auto, fora) =>
        Exportador.Excel(caminho, ano, mes, cfg, rows, auto, fora));

    private void Exportar(string filtro, string ext, string titulo,
                          Action<string, int, int, Config, List<Atend>, Auto, Dictionary<long, int>> gerar)
    {
        int ano = (int)_nudAno.Value;
        int mes = _cbMes.SelectedIndex + 1;
        using var sfd = new SaveFileDialog
        {
            Filter = filtro,
            DefaultExt = ext,
            FileName = $"ATENDIMENTO_PORTARIA_{Calc.Meses[mes - 1].ToUpper()}_{ano}.{ext}",
        };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;

        var cfg = _db.LerConfig();
        var rows = _db.ListarMes(ano, mes);
        var auto = Calc.HorasAutomaticas(ano, mes, cfg);
        var fora = Calc.ForaPorId(rows, cfg);
        try
        {
            gerar(sfd.FileName, ano, mes, cfg, rows, auto, fora);
            MessageBox.Show(this, $"Arquivo salvo em:\n{sfd.FileName}", titulo);
        }
        catch (IOException)
        {
            MessageBox.Show(this, "Não foi possível salvar. Feche o arquivo e tente de novo.", titulo);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _db.Dispose();
        base.Dispose(disposing);
    }
}
