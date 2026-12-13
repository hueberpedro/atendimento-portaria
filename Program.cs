namespace AtendimentoPortaria;

internal static class Program
{
    private const string NomeTrava = "AtendimentoPortaria.DiarioAtendimento";

    [STAThread]
    private static void Main()
    {
        // Só uma janela por vez neste computador.
        using var trava = new Mutex(true, NomeTrava, out bool primeiraInstancia);
        if (!primeiraInstancia)
        {
            MessageBox.Show("O programa já está aberto. Veja na barra de tarefas.",
                "Atendimento de Portaria – Diário de Atendimento", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
