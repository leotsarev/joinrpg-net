using Bunit;
using JoinRpg.Blazor.Client.ApiClients;
using JoinRpg.Blazor.Client.Incomes;
using JoinRpg.Common.PrimitiveTypes;
using JoinRpg.DomainTypes.Finances;
using JoinRpg.Web.Finances.BudgetItems;
using JoinRpg.Web.Finances.Incomes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xunit;

namespace JoinRpg.Blazor.Client.Test;

/// <summary>«Мои доходы» на странице «Мои деньги» (ADR033 §5): итог полученного и грид без мастера, только просмотр.</summary>
public class MyIncomesLoaderTest : BunitContext
{
    private static readonly ProjectIdentification ProjectId = new(1);

    private static readonly BudgetItemViewModel Received = new(
        new BudgetItemIdentification(ProjectId, 1),
        "Спонсор",
        "Спонсоры",
        PlannedQuantity: 1,
        PlannedPrice: 10000,
        ActualQuantity: 1,
        ActualPrice: 7000,
        OccurredAt: null,
        State: BudgetItemStateView.Approved,
        MasterName: "Иван Мастеров",
        CreatedByName: "Иван Мастеров");

    private static readonly BudgetItemViewModel[] Incomes =
    [
        Received,
        // Запланированный: факта нет — в «Получено» не входит
        Received with { BudgetItemId = new BudgetItemIdentification(ProjectId, 2), Name = "Грант", ActualQuantity = null, ActualPrice = null },
        // Удалённый — не входит ни в какие суммы
        Received with { BudgetItemId = new BudgetItemIdentification(ProjectId, 3), Name = "Ошибочный", ActualPrice = 5000, State = BudgetItemStateView.Rejected },
    ];

    public MyIncomesLoaderTest()
    {
        Services.AddSingleton<IIncomesClient>(new FakeIncomesClient(Incomes));
        Services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void ReceivedTotalCountsOnlyFactOfNotDeleted()
    {
        var cut = Render<MyIncomesLoader>(p => p.Add(x => x.ProjectId, ProjectId));

        cut.Markup.ShouldContain("Получено:");
        cut.FindAll("b").Select(e => e.TextContent.Trim()).ToArray().ShouldBe(["7000"]);
    }

    [Fact]
    public void MasterColumnHiddenAndNoActions()
    {
        var cut = Render<MyIncomesLoader>(p => p.Add(x => x.ProjectId, ProjectId));

        cut.FindAll("th").ShouldNotContain(header => header.TextContent.Trim() == "Мастер");
        cut.Markup.ShouldNotContain("Иван Мастеров");
        cut.Markup.ShouldContain("Грант");
        cut.FindAll("button").ShouldBeEmpty();
    }

    private sealed class FakeIncomesClient(BudgetItemViewModel[] myIncomes) : IIncomesClient
    {
        public Task<IReadOnlyList<BudgetItemViewModel>> GetMyIncomes(ProjectIdentification projectId)
            => Task.FromResult<IReadOnlyList<BudgetItemViewModel>>(myIncomes);

        public Task<IReadOnlyList<BudgetItemViewModel>> GetIncomes(ProjectIdentification projectId)
            => throw new NotSupportedException();

        public Task<bool> CanManageMoney(ProjectIdentification projectId) => throw new NotSupportedException();

        public Task<IReadOnlyCollection<string>> GetCategoryPathSuggestions(ProjectIdentification projectId)
            => throw new NotSupportedException();

        public Task<UserIdentification> GetCurrentUser(ProjectIdentification projectId)
            => throw new NotSupportedException();

        public Task<BudgetItemIdentification> CreateIncome(ProjectIdentification projectId, BudgetItemEditViewModel model)
            => throw new NotSupportedException();

        public Task EditIncome(BudgetItemIdentification incomeId, BudgetItemEditViewModel model)
            => throw new NotSupportedException();

        public Task SetIncomeActual(BudgetItemIdentification incomeId, IncomeActualDto model)
            => throw new NotSupportedException();

        public Task DeleteIncome(BudgetItemIdentification incomeId)
            => throw new NotSupportedException();
    }
}
