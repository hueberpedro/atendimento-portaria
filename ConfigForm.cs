namespace AtendimentoPortaria;

/// <summary>Diálogo para ajustar os horários automáticos (valem para todos os meses).</summary>
public class ConfigForm : Form
{
    private readonly TextBox _ini = new() { Width = 70 };
    private readonly TextBox _fim = new() { Width = 70 };
    private readonly TextBox _dom = new() { Width = 70 };

    public Config Resultado { get; private set; }

    public ConfigForm(Config atual)
    {
        Text = "Configurar horários automáticos";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Font;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(10);
        Font = new Font("Segoe UI", 9f);

        _ini.Text = atual.NoturnoInicio;
        _fim.Text = atual.NoturnoFim;
        _dom.Text = atual.DomingoInicio;

        var tl = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 5, Padding = new Padding(4) };
        Linha(tl, 0, "Atendimento diário – início:", _ini);
        Linha(tl, 1, "Atendimento diário – fim (manhã seguinte):", _fim);
        Linha(tl, 2, "Domingo – início (vai até o fim da manhã de segunda):", _dom);

        var aviso = new Label
        {
            Text = "Atenção: a mudança vale para todos os meses (os totais são recalculados).",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Margin = new Padding(0, 8, 0, 0),
        };
        tl.Controls.Add(aviso, 0, 3);
        tl.SetColumnSpan(aviso, 2);

        var ok = new Button { Text = "Salvar", AutoSize = true, DialogResult = DialogResult.None };
        ok.Click += (_, _) => Confirmar();
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
        var botoes = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        botoes.Controls.Add(cancelar);
        botoes.Controls.Add(ok);
        tl.Controls.Add(botoes, 0, 4);
        tl.SetColumnSpan(botoes, 2);

        Controls.Add(tl);
        AcceptButton = ok;
        CancelButton = cancelar;
    }

    private static void Linha(TableLayoutPanel tl, int linha, string rotulo, Control campo)
    {
        tl.Controls.Add(new Label { Text = rotulo, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0, 6, 12, 6) }, 0, linha);
        tl.Controls.Add(campo, 1, linha);
    }

    private void Confirmar()
    {
        try
        {
            var ni = Calc.ParseHora(_ini.Text);
            var nf = Calc.ParseHora(_fim.Text);
            var di = Calc.ParseHora(_dom.Text);
            if (di.TotalMinutes > ni.TotalMinutes)
            {
                MessageBox.Show(this,
                    "O início de domingo deve ser igual ou anterior ao início do atendimento diário.",
                    "Horário inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Resultado = new Config(Calc.Hm(ni), Calc.Hm(nf), Calc.Hm(di));
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException)
        {
            MessageBox.Show(this, "Use o formato HH:MM.", "Horário inválido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
