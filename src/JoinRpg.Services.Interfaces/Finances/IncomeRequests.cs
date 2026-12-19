namespace JoinRpg.Services.Interfaces;

/// <param name="MasterId">Мастер, получивший деньги на руки. Без <see cref="Permission.CanManageMoney"/> —
/// только сам создающий (ADR033 §4)</param>
/// <param name="CategoryPath">Полный путь категории доходов через «\», «Спонсоры\Магазины»; сервис делает find-or-create
/// в дереве доходов</param>
/// <param name="OccurredAt">Дата дохода; может быть указана и у планового дохода (без факта)</param>
/// <param name="Description">Описание (markdown)</param>
/// <param name="ActualQuantity">Фактическое количество; задаётся только в паре с <paramref name="ActualPrice"/></param>
/// <param name="ActualPrice">Фактическая цена; задаётся только в паре с <paramref name="ActualQuantity"/></param>
public record CreateIncomeRequest(
    UserIdentification MasterId,
    string Name,
    string CategoryPath,
    int PlannedQuantity,
    decimal PlannedPrice,
    DateOnly? OccurredAt,
    MarkdownString? Description,
    int? ActualQuantity = null,
    decimal? ActualPrice = null);

/// <param name="MasterId">Мастер, получивший деньги на руки</param>
/// <param name="CategoryPath">Полный путь категории доходов через «\»; сервис делает find-or-create в дереве доходов</param>
/// <param name="OccurredAt">Дата дохода; может быть указана и у планового дохода (без факта)</param>
/// <param name="Description">Описание (markdown)</param>
/// <param name="ActualQuantity">Фактическое количество; задаётся только в паре с <paramref name="ActualPrice"/></param>
/// <param name="ActualPrice">Фактическая цена; задаётся только в паре с <paramref name="ActualQuantity"/></param>
public record EditIncomeRequest(
    UserIdentification MasterId,
    string Name,
    string CategoryPath,
    int PlannedQuantity,
    decimal PlannedPrice,
    DateOnly? OccurredAt,
    MarkdownString? Description,
    int? ActualQuantity = null,
    decimal? ActualPrice = null);

/// <param name="OccurredAt">Дата получения денег</param>
public record IncomeActualRequest(
    int ActualQuantity,
    decimal ActualPrice,
    DateOnly OccurredAt);
