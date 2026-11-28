# Arrumador

Organizador de pastas para Windows com regras visuais. Separa instaladores, PDFs, imagens e vídeos em subpastas, manda arquivos antigos para a Lixeira e mostra o que está ocupando espaço. Antes de qualquer mudança, ele mostra uma prévia.

Feito em **C# + WinUI 3** (Windows App SDK), empacotado como MSIX.

![Visão geral](docs/visao-geral.png)

## Recursos

- **Visão geral:** espaço ocupado por tipo de arquivo, maiores arquivos, arquivos parados há mais de 90 dias e duplicados (comparados por SHA-256).
- **Regras:** condições por extensão, "nome contém", dias na pasta e tamanho mínimo. Ações: mover para uma pasta ou enviar para a Lixeira. A ordem de prioridade muda arrastando.
- **Organizar:** prévia com seleção. Nada muda até clicar em **Aplicar**, e o **Desfazer** devolve o que foi movido.

![Organizar](docs/organizar.png)

### Segurança

- Exclusões **sempre** vão para a Lixeira do Windows.
- Só mexe no primeiro nível da pasta, para não reorganizar o que já foi organizado.
- Ignora arquivos ocultos ou de sistema e downloads em andamento (`.crdownload`, `.part`, `.tmp`).
- Nunca sobrescreve: nomes repetidos viram `arquivo (1).ext`.
- Não faz nenhuma conexão de rede e não coleta dados.

## Como compilar

1. Visual Studio 2022 (17.12 ou superior) ou 2026, com a carga de trabalho **Desenvolvimento de aplicativos WinUI**.
2. Abra `Arrumador.sln`, selecione a plataforma **x64** e aperte **F5**.

O projeto usa .NET 9 e Windows App SDK 1.7. Requer Windows 10 1809 ou superior.

## Estrutura

```
Arrumador/
├─ App.xaml(.cs)            → inicialização e estilos compartilhados
├─ MainWindow.xaml(.cs)     → janela, menu lateral e seletor de pasta
├─ AppState.cs              → pasta atual + lista de regras
├─ Models/                  → Rule, PlanItem, modelos da análise
├─ Services/
│  ├─ RuleEngine.cs         → avalia regras e monta a prévia
│  ├─ FileOps.cs            → mover / Lixeira / desfazer
│  ├─ FolderAnalyzer.cs     → estatísticas, maiores, antigos, duplicados
│  ├─ FileCategories.cs     → extensão → categoria (cor e ícone)
│  ├─ PathDisplay.cs        → caminhos amigáveis, sem expor o usuário
│  └─ RuleStore.cs          → salvar/carregar JSON + regras modelo
├─ Views/                   → Visão geral, Regras, Organizar, editor de regra
└─ Assets/                  → ícones do pacote MSIX
```

## Contribuindo

Issues e pull requests são bem-vindos: bugs, novas condições de regra, melhorias visuais e traduções.

## Licença

Código sob a licença [MIT](LICENSE).

O nome **"Arrumador"** e o ícone do app não fazem parte da licença. Se você publicar uma versão derivada, use outro nome e outro ícone.
