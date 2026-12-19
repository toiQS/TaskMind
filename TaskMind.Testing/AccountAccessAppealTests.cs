using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class AccountAccessAppealTests
{
    [TestMethod]
    public void Submit_RequiresRestrictedAccount_AndCapturesItsStatus()
    {
        var account = CreateUser();

        Assert.IsFalse(AccountAccessAppeal.Submit(account, "Please review.").IsSuccess);

        account.UpdateStatus(EntityStatus.Blocked);
        var appeal = AccountAccessAppeal.Submit(account, "Please review.");

        Assert.IsTrue(appeal.IsSuccess);
        Assert.AreEqual(EntityStatus.Blocked, appeal.Data!.AccountStatusAtSubmission);
        Assert.AreEqual(account.Id, appeal.Data.AccountId);
        Assert.AreEqual(AccountAccessAppealStatus.Pending, appeal.Data.AppealStatus);
    }

    [TestMethod]
    public void Accept_RestoresAccountAndRecordsDecision()
    {
        var account = CreateUser();
        account.UpdateStatus(EntityStatus.Paused);
        var submittedAt = DateTimeOffset.UtcNow.AddMinutes(-2);
        var appeal = AccountAccessAppeal.Submit(account, "The restriction was mistaken.", submittedAt).Data!;
        var admin = CreateAdmin();

        var result = appeal.Decide(
            admin,
            account,
            AccountAccessAppealStatus.Accepted,
            "Access restored after review.",
            submittedAt.AddMinutes(1));

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(EntityStatus.Active, account.Status);
        Assert.AreEqual(AccountAccessAppealStatus.Accepted, appeal.AppealStatus);
        Assert.AreEqual(admin.Id, appeal.DecidedByAdminId);
        Assert.IsNotNull(appeal.DecidedAtUtc);
    }

    [TestMethod]
    public void Reject_KeepsAccountRestricted_AndPreventsSecondDecision()
    {
        var account = CreateUser();
        account.UpdateStatus(EntityStatus.Blocked);
        var appeal = AccountAccessAppeal.Submit(account, "Please review.").Data!;
        var admin = CreateAdmin();
        var now = DateTimeOffset.UtcNow;

        var firstDecision = appeal.Decide(
            admin, account, AccountAccessAppealStatus.Rejected, "Restriction remains.", now);
        var secondDecision = appeal.Decide(
            admin, account, AccountAccessAppealStatus.Accepted, "Try again.", now.AddMinutes(1));

        Assert.IsTrue(firstDecision.IsSuccess);
        Assert.IsFalse(secondDecision.IsSuccess);
        Assert.AreEqual(EntityStatus.Blocked, account.Status);
        Assert.AreEqual(AccountAccessAppealStatus.Rejected, appeal.AppealStatus);
    }

    [TestMethod]
    public void Accept_RejectsWrongAccountOrSelfReviewWithoutChangingAppeal()
    {
        var account = CreateUser();
        account.UpdateStatus(EntityStatus.Blocked);
        var appeal = AccountAccessAppeal.Submit(account, "Please review.").Data!;
        var otherAccount = CreateUser();
        var now = DateTimeOffset.UtcNow;

        var wrongAccountResult = appeal.Decide(
            CreateAdmin(), otherAccount, AccountAccessAppealStatus.Accepted, "Approved.", now);
        var targetAdmin = CreateAdmin();
        targetAdmin.UpdateStatus(EntityStatus.Blocked);
        var selfReviewAppeal = AccountAccessAppeal.Submit(targetAdmin, "Please review.").Data!;
        var selfReviewResult = selfReviewAppeal.Decide(
            targetAdmin, targetAdmin, AccountAccessAppealStatus.Accepted, "Approved.", now);

        Assert.IsFalse(wrongAccountResult.IsSuccess);
        Assert.IsFalse(selfReviewResult.IsSuccess);
        Assert.AreEqual(AccountAccessAppealStatus.Pending, appeal.AppealStatus);
        Assert.AreEqual(EntityStatus.Blocked, account.Status);
    }

    private static User CreateUser()
    {
        var result = User.CreateUser(
            "123456789012", $"user-{Guid.NewGuid():N}@example.com", "password-hash");
        Assert.IsTrue(result.IsSuccess);
        return result.Data!;
    }

    private static Admin CreateAdmin()
    {
        var result = Admin.Create(
            "123456789012", $"admin-{Guid.NewGuid():N}@example.com", "password-hash");
        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(result.Data!.Verify().IsSuccess);
        return result.Data;
    }
}
