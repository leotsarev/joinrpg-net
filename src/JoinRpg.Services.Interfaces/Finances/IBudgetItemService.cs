namespace JoinRpg.Services.Interfaces;

/// <summary>
/// Статьи бюджета проекта (ADR030, ADR033): расходы и прочие доходы.
/// <para>
/// Расходы: создавать может любой мастер; править — любой мастер свои расходы или созданные им;
/// одобрять/отклонять — только с <see cref="Permission.CanManageMoney"/>.
/// </para>
/// <para>
/// Доходы согласования не проходят и сразу <see cref="BudgetItemState.Approved"/>. Без
/// <see cref="Permission.CanManageMoney"/> мастер может только создать доход на себя и один раз записать
/// факт у своего (<see cref="BudgetItemInfo.MasterId"/>) дохода; всё остальное — правка, смена мастера,
/// повторная запись факта, удаление — только с <see cref="Permission.CanManageMoney"/>. Автор дохода
/// прав на него не получает.
/// </para>
/// <para>
/// Каждая операция проверяет вид статьи: операции расхода на доходе и операции дохода на расходе
/// бросают <see cref="JoinRpgEntityNotFoundException"/>.
/// </para>
/// </summary>
public interface IBudgetItemService
{
    Task<BudgetItemIdentification> CreateExpense(ProjectIdentification projectId, CreateExpenseRequest request);

    /// <summary>Правит расход. Возвращает true, если в этой правке одобрение сброшено
    /// (переход Approved → Proposed) — вызывающий код может восстановить его, если у
    /// редактирующего есть <see cref="Permission.CanManageMoney"/>.</summary>
    Task<bool> EditExpense(BudgetItemIdentification expenseId, EditExpenseRequest request);

    Task SetExpenseActual(BudgetItemIdentification expenseId, ExpenseActualRequest request);

    Task ApproveExpense(BudgetItemIdentification expenseId, MarkdownString? comment);

    Task RejectExpense(BudgetItemIdentification expenseId, MarkdownString? comment);

    /// <summary>Создаёт доход сразу в состоянии <see cref="BudgetItemState.Approved"/>. Без
    /// <see cref="Permission.CanManageMoney"/> — только на себя.</summary>
    Task<BudgetItemIdentification> CreateIncome(ProjectIdentification projectId, CreateIncomeRequest request);

    /// <summary>Правит доход целиком, включая мастера и факт; состояние не меняется. Только с
    /// <see cref="Permission.CanManageMoney"/>; удалённый доход править нельзя.</summary>
    Task EditIncome(BudgetItemIdentification incomeId, EditIncomeRequest request);

    /// <summary>Записывает факт дохода («Получил»); состояние не меняется. Мастер дохода — только пока
    /// факта нет, с <see cref="Permission.CanManageMoney"/> — всегда; у удалённого дохода нельзя.</summary>
    Task SetIncomeActual(BudgetItemIdentification incomeId, IncomeActualRequest request);

    /// <summary>Мягко удаляет доход: переводит в <see cref="BudgetItemState.Rejected"/> с записью в истории.
    /// Только с <see cref="Permission.CanManageMoney"/>; повторное удаление ничего не делает.</summary>
    Task DeleteIncome(BudgetItemIdentification incomeId);

    /// <summary>
    /// Полные пути категорий вида <paramref name="kind"/> для подсказок поля «Категория»: категории
    /// с хотя бы одной не отклонённой статьёй плюс все их предки (промежуточные уровни тоже выбираемы),
    /// без дублей, по алфавиту.
    /// </summary>
    Task<IReadOnlyCollection<string>> LoadCategoryPathSuggestions(ProjectIdentification projectId, BudgetItemKind kind);
}
