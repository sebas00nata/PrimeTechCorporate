# App BussTrack (Android)

Aplicação Android do BussTrack, feita em **.NET MAUI 10** (C#). Cinco separadores: **Início**, **Autocarros**,
**Mapa**, **Horários** e **Perfil**.

## Abrir e compilar

> [!IMPORTANT]
> Abre sempre pelo atalho **`C:\BussTrack\BussTrack.slnx`**. O caminho verdadeiro tem "ç" e "ã"
> (`Programação`) e a ferramenta do Android (aapt2) falha com esses caracteres. O atalho aponta para esta pasta.

- Os ficheiros gerados (`bin/` e `obj/`) vão para `C:\BussTrackBuild`, fora do OneDrive (ver `Directory.Build.props`).
- Emulador centrado no ecrã: `powershell -ExecutionPolicy Bypass -File C:\BussTrack\abrir-emulador.ps1`.
- Testes: `dotnet test BussTrack.Tests`.

## Estrutura

```
app/
├── BussTrack.slnx            solução (abrir no Visual Studio)
├── Directory.Build.props     manda bin/obj para C:\BussTrackBuild
├── abrir-emulador.ps1        abre o emulador Android
├── medir-mapa.ps1            mede a fluidez do mapa num telemóvel ligado
├── medir-trocas.ps1          mede as trocas de separador
├── BussTrack/                a aplicação
│   ├── Views/                ecrãs (Início, Autocarros, Mapa, Horários, Perfil, Conta)
│   ├── ViewModels/           dados do ecrã Início
│   ├── Models/               linhas, paragens, viagens, calendário escolar, link da app
│   ├── Services/             dados do Supabase (com cópia no telemóvel), conta, favoritas
│   ├── Controls/             barra de separadores, calendário pequeno, botões
│   ├── Platforms/Android/    arranque Android e o link busstrack://entrar
│   └── Resources/            ícones, tipos de letra, estilos e os JSON das linhas (Raw/)
└── BussTrack.Tests/          testes (xUnit) da lógica que não depende do ecrã
```

## Dados

- As linhas e os horários vêm do Supabase (função `dados_app()`, ver [`../base-dados/`](../base-dados/)).
  A app nunca espera pela rede: usa a cópia guardada e procura horários novos em segundo plano.
- Na primeira vez usa os JSON de `BussTrack/Resources/Raw/`, tirados dos PDFs da Ribatejana.
- Mapa: Mapsui com o mapa CARTO (ou OpenStreetMap sem chave); traçados das linhas calculados com OSRM.
