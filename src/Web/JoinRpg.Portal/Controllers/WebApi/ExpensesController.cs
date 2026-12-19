using JoinRpg.Data.Interfaces;
using JoinRpg.Domain;
using JoinRpg.DomainTypes.Finances;
using JoinRpg.Helpers;
using JoinRpg.Interfaces;
using JoinRpg.Portal.Helpers;
using JoinRpg.Portal.Infrastructure.Authorization;
using JoinRpg.Services.Interfaces;
using JoinRpg.Web.Finances.BudgetItems;
using JoinRpg.Web.Finances.Expenses;
using JoinRpg.Web.Models.Exporters;
using Microsoft.AspNetCore.Mvc;
using static JoinRpg.Portal.Controllers.WebApi.BudgetItemWebMapping;

namespace JoinRpg.Portal.Controllers.WebApi;

/// <summary>
/// Расходы проекта (ADR030). Смотреть может любой мастер; создавать — любой мастер;
/// править — мастер свои расходы или созданные им (проверяет сервис); одобрять/отклонять —
/// только с <see cref="Permission.CanManageMoney"/>.
/// </summary>
[Route("/webapi/{projectId}/expenses/[action]")]
[RequireMaster]
[ApiController]
public class ExpensesController(
    IBudgetItemRepository expenseRepository,
    IBudgetItemService expenseService,
    ICurrentUserAccessor currentUserAccessor,
    IProjectMetadataRepository projectMetadataRepository,
    IExportDataService exportDataService,
    IUriService uriService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BudgetItemViewModel>>> List(ProjectIdentification projectId)
    {
        var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
        return Ok(ToDtos(projectInfo, await expenseRepository.GetBudgetItems(projectId, BudgetItemKind.Expense)));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BudgetItemViewModel>>> My(ProjectIdentification projectId)
    {
        var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
        return Ok(ToDtos(projectInfo, await expenseRepository.GetBudgetItemsByMaster(projectId, currentUserAccessor.UserIdentification, BudgetItemKind.Expense)));
    }

    /// <summary>Может ли текущий мастер одобрять и отклонять расходы — для кнопок на странице.</summary>
    [HttpGet]
    public async Task<ActionResult<bool>> CanManageMoney(ProjectIdentification projectId)
    {
        var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
        return Ok(projectInfo.HasMasterAccess(currentUserAccessor, Permission.CanManageMoney));
    }

    /// <summary>Полные пути категорий с не отклонёнными расходами и их предков — подсказки поля «Категория».</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<string>>> CategoryPathSuggestions(ProjectIdentification projectId)
        => Ok(await expenseService.LoadCategoryPathSuggestions(projectId, BudgetItemKind.Expense));

    /// <summary>Текущий пользователь — мастер по умолчанию в форме нового расхода.</summary>
    [HttpGet]
    public ActionResult<UserIdentification> CurrentUser(ProjectIdentification projectId)
        => Ok(currentUserAccessor.UserIdentification);

    /// <summary>Выгрузка расходов проекта в Excel/CSV — зеркало грида страницы «Расходы».</summary>
    [HttpGet]
    public async Task<ActionResult> Export(ProjectIdentification projectId, string? export)
    {
        var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
        var expenses = await expenseRepository.GetBudgetItems(projectId, BudgetItemKind.Expense);
        var exportType = ExportTypeNameParserHelper.ToExportType(export) ?? ExportType.ExcelXml;
        var masterNames = MasterNames(projectInfo);
        var items = expenses.Select(expense => new ExpenseExportItem(
            expense.BudgetItemId.BudgetItemId,
            CategoryPathText(expense),
            expense.Name,
            masterNames[expense.MasterId],
            expense.PlannedQuantity,
            expense.PlannedPrice,
            expense.ActualQuantity,
            expense.ActualPrice,
            expense.State.ToView().GetDisplayName(),
            expense.OccurredAt,
            expense.Description)).ToArray();
        var generator = exportDataService.GetGenerator(exportType, items, new ExpenseExporter(uriService));
        return GeneratorResultHelper.Result(projectInfo.ProjectName.Value + ": Расходы", generator);
    }

    [HttpPost]
    public async Task<ActionResult<BudgetItemIdentification>> Create(ProjectIdentification projectId, BudgetItemEditViewModel model)
    {
        var id = await expenseService.CreateExpense(projectId, new CreateExpenseRequest(
            model.MasterId!,
            model.Name,
            model.CategoryPath,
            model.PlannedQuantity!.Value,
            model.PlannedPrice!.Value,
            model.OccurredAt,
            ToMarkdown(model.Description),
            model.ActualQuantity,
            model.ActualPrice));
        // Финансовый администратор одобряет свой расход молча — отдельным вызовом (отдельная транзакция)
        var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
        if (projectInfo.HasMasterAccess(currentUserAccessor, Permission.CanManageMoney))
        {
            await expenseService.ApproveExpense(id, comment: null);
        }
        return Ok(id);
    }

    // expenseId биндится типизированным: голое число смёрживается биндером с projectId маршрута
    // и проверяется на совпадение проекта (ProjectEntityIdModelBinder).
    [HttpPost]
    public async Task<ActionResult> Edit(ProjectIdentification projectId, [FromQuery] BudgetItemIdentification expenseId, BudgetItemEditViewModel model)
    {
        var approvalReset = await expenseService.EditExpense(expenseId, new EditExpenseRequest(
            model.MasterId!,
            model.Name,
            model.CategoryPath,
            model.PlannedQuantity!.Value,
            model.PlannedPrice!.Value,
            model.OccurredAt,
            ToMarkdown(model.Description),
            model.ActualQuantity,
            model.ActualPrice));
        // Одобрение сброшено правкой, а редактирующий — финансовый администратор:
        // восстанавливаем одобрение отдельным вызовом (отдельная транзакция), как при создании
        if (approvalReset)
        {
            var projectInfo = await projectMetadataRepository.GetProjectMetadata(projectId);
            if (projectInfo.HasMasterAccess(currentUserAccessor, Permission.CanManageMoney))
            {
                await expenseService.ApproveExpense(expenseId, comment: null);
            }
        }
        return Ok();
    }

    [HttpPost]
    public async Task<ActionResult> SetActual(ProjectIdentification projectId, [FromQuery] BudgetItemIdentification expenseId, ExpenseActualDto model)
    {
        await expenseService.SetExpenseActual(expenseId, new ExpenseActualRequest(model.ActualQuantity, model.ActualPrice, model.SpentAt));
        return Ok();
    }

    [HttpPost]
    [RequireMaster(Permission.CanManageMoney)]
    public async Task<ActionResult> Approve(ProjectIdentification projectId, [FromQuery] BudgetItemIdentification expenseId, ExpenseCommentRequest? comment)
    {
        await expenseService.ApproveExpense(expenseId, ToMarkdown(comment?.Comment));
        return Ok();
    }

    [HttpPost]
    [RequireMaster(Permission.CanManageMoney)]
    public async Task<ActionResult> Reject(ProjectIdentification projectId, [FromQuery] BudgetItemIdentification expenseId, ExpenseCommentRequest? comment)
    {
        await expenseService.RejectExpense(expenseId, ToMarkdown(comment?.Comment));
        return Ok();
    }
}

/// <summary>Опциональный комментарий к решению по расходу (markdown).</summary>
public record ExpenseCommentRequest(string? Comment);
