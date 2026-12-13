# Atendimento de Portaria — Diário de Atendimento

Aplicativo desktop para Windows que controla as horas de atendimento da
portaria de um condomínio residencial: registra cada chamado, soma as horas
automáticas das janelas fixas e gera o relatório mensal em Excel e PDF.

> Versão de vitrine: nenhum nome real de condomínio, atendente ou porteiro
> acompanha o código. Os exemplos são fictícios e genéricos
> (ex.: "Atendente Exemplo", "Porteiro Exemplo").

## O problema

O atendimento da portaria tem uma janela fixa diária (por padrão, das 22:00 às
06:00, com extensão aos domingos a partir das 14:00) e, fora dela, chamados
avulsos que precisam ser registrados um a um. Fechar o mês na mão significa
somar horas, descontar o que já está dentro da janela automática para não
contar duas vezes e montar a planilha do relatório — trabalho repetitivo e
sujeito a erro.

## A solução

Um programa C# (WinForms) com banco **SQLite local**: o operador registra data,
início, fim, atendente e porteiro de cada chamado, e o aplicativo calcula
sozinho a duração, quanto dela cai fora da janela automática e os totais do
mês. No fechamento, exporta o relatório formatado em Excel ou PDF, pronto
para enviar.

## Funcionalidades

- Registro de atendimentos com edição e exclusão; duração calculada na hora,
  inclusive chamados que passam da meia-noite.
- **Janelas automáticas configuráveis** (início/fim diário e início de
  domingo) em "Configurar horários"; os totais de todos os meses são
  recalculados a partir da configuração.
- Cálculo do tempo **fora da janela** por chamado, sem dupla contagem do que
  já está coberto pelas horas automáticas.
- Totais do mês na tela: horas automáticas, chamados fora da janela e total
  geral, além de uma aba de **resumo diário** (domingos destacados).
- Sugestão de nomes de atendente/porteiro a partir dos registros anteriores.
- Exportações: **backup CSV** de todos os registros, **planilha Excel**
  (.xlsx, com aba de atendimentos e aba de resumo diário, fórmulas de soma) e
  **relatório PDF** formatado.
- Instância única: abrir o programa de novo apenas avisa que ele já está aberto.

## Stack

- **C# / .NET 8** — WinForms, interface montada em código (sem designer)
- **SQLite** via Microsoft.Data.Sqlite — banco local `atendimento.db`, criado
  automaticamente na primeira execução
- **ClosedXML** — geração da planilha Excel
- **QuestPDF** (licença Community) — geração do relatório PDF
- **Inno Setup 6** — instalador por usuário, sem precisar de administrador

## Como compilar e rodar

Pré-requisitos: Windows 10/11 e [.NET 8 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run --project AtendimentoPortaria.csproj
```

Na primeira execução o banco `atendimento.db` é criado ao lado do executável,
já com os horários automáticos padrão (22:00–06:00; domingo a partir das
14:00). Nenhum dado de exemplo é inserido: a lista começa vazia.

### Gerar o instalador

Com o .NET 8 SDK e o Inno Setup 6 instalados, execute `build.bat` na pasta do
projeto. Ele publica o programa (arquivo único, win-x64) e gera
`dist\Instalador_AtendimentoPortaria_v3.exe`. A instalação é por usuário, em
`%LOCALAPPDATA%\AtendimentoPortaria`, e o computador de destino precisa do
**.NET 8 Desktop Runtime**.

## Estrutura

```
Program.cs        # ponto de entrada e trava de instância única
MainForm.cs       # tela principal: registro, listas, totais e exportações
ConfigForm.cs     # diálogo dos horários automáticos
Calc.cs           # regras de horas, janelas e formatação
Banco.cs          # acesso ao SQLite (atendimentos e configuração)
Exportador.cs     # backup CSV, planilha Excel e relatório PDF
build.bat         # publica o app e gera o instalador
installer.iss     # script do Inno Setup
```

## Privacidade

Todos os dados ficam no arquivo SQLite local do computador onde o programa
roda. Este repositório não contém banco de dados nem registros reais; o
`.gitignore` bloqueia `*.db` e as exportações geradas.
