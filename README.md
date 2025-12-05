# MyEventos

Pequeno app WPF para gestão de eventos, orçamentos mensais e relatórios. Stack: .NET, EF Core com SQLite, CommunityToolkit.Mvvm.

## Estrutura rápida
- `MyEventos.Domain` – entidades (`Evento`, `Cargo`, `OrcamentoMensal`, `EventoStatusHelper`).
- `MyEventos.Infrastructure` – `DbContext`, migrations, `DatabasePath`.
- `MyEventos.Application` – serviços (`EventoService`, `OrcamentoService`, `CargoService`), helpers de mês (`MonthInfos`).
- `MyEventos.UI` – WPF (Views/ViewModels), helpers (recorrência, status palette, weekday labels).

## Rodando
```powershell
dotnet build
dotnet run --project MyEventos.UI
```

## Convenções importantes
- **Status**: use `EventoStatusHelper`/`StatusPalette` para normalizar e exibir (default storage: `EventoStatusHelper.DefaultStorage`).
- **Meses**: itere sempre via `MonthInfos.All` para evitar off-by-one e manter labels.
- **Dias da semana**: use `WeekdayInfos` para cabeçalhos/labels.
- **Filtros de eventos**: prefira as extensões `WhereActive`/`WhereCompleted` em consultas.
- **Mapeamento para UI**: use `EventoDisplayMapper` para montar modelos de exibição (status, hora, departamento, valores) a partir de `Evento`.

## Fluxos principais
- Calendário: `CalendarViewModel` + `CalendarView` (criação, edição, recorrência, filtros).
- Dashboard: KPIs, próximos eventos, contadores concluídos.
- Relatórios: cartões por mês, detalhamento de eventos ativos (cancelados são filtrados).
- Dimensionamento financeiro: `FinanceViewModel` com snapshot de cargos (Motorista/Ajudante).

## Migrations (default de status)
Ao gerar novas migrations, alinhe o default da coluna `Status` com `EventoStatusHelper.DefaultStorage` (ex.: `HasDefaultValue(EventoStatusHelper.DefaultStorage)` ou `defaultValue: EventoStatusHelper.DefaultStorage` no `AddColumn`).

## Testes manuais recomendados
- Criar/editar eventos com cada status e conferir cores/badges no Calendário, Dashboard e Relatórios.
- Recorrência: criar série, editar e excluir (single/this-and-future/whole series).
- Dimensionamento: alterar valores de Motorista/Ajudante e verificar Totais do mês/ano.

## Troubleshooting
- Se o app não abre o banco: verifique o caminho em `DatabasePath.EnsureAndGetPath()`.
- Se status aparecer sem cor: confirme binding para `StatusToBrushConverter`/`StatusPalette`.
