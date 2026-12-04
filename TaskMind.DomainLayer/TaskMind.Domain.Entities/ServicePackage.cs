using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(PackageCode), IsUnique = true)]
public sealed class ServicePackage : AggregateRoot
{
    public string PackageCode { get; private set; } = string.Empty;
    public ServicePackageScope Scope { get; private set; }
    public Money Price { get; private set; } = Money.Of(0);
    public ServiceBillingCycle BillingCycle { get; private set; }
    public bool IsActive { get; private set; } = true;

    private readonly List<ServicePackageBenefit> _benefits = new();
    public IReadOnlyCollection<ServicePackageBenefit> Benefits => _benefits.AsReadOnly();

    private ServicePackage() { }

    private ServicePackage(
        string packageCode,
        string name,
        ServicePackageScope scope,
        Money price,
        ServiceBillingCycle billingCycle,
        IEnumerable<string> benefits)
    {
        PackageCode = packageCode.Trim();
        SetName(name.Trim());
        Scope = scope;
        Price = price;
        BillingCycle = billingCycle;
        _benefits.AddRange(benefits.Select(ServicePackageBenefit.Create));
    }

    public static Result<ServicePackage> Create(
        string packageCode,
        string name,
        ServicePackageScope scope,
        Money price,
        ServiceBillingCycle billingCycle,
        IEnumerable<string>? benefits = null)
    {
        var benefitList = benefits?.ToArray() ?? Array.Empty<string>();
        if (string.IsNullOrWhiteSpace(packageCode) || packageCode.Length > 50)
            return Result<ServicePackage>.Failure("Mã gói dịch vụ bắt buộc và tối đa 50 ký tự.");
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result<ServicePackage>.Failure("Tên gói dịch vụ bắt buộc và tối đa 100 ký tự.");
        if (!Enum.IsDefined(scope) || !Enum.IsDefined(billingCycle))
            return Result<ServicePackage>.Failure("Phạm vi hoặc chu kỳ thanh toán không hợp lệ.");
        if (price is null)
            return Result<ServicePackage>.Failure("Giá gói dịch vụ không hợp lệ.");
        if (benefitList.Length > 50 ||
            benefitList.Any(item => string.IsNullOrWhiteSpace(item) || item.Length > 200))
            return Result<ServicePackage>.Failure("Quyền lợi gói dịch vụ không hợp lệ.");

        return Result<ServicePackage>.Success(new ServicePackage(
            packageCode, name, scope, price, billingCycle, benefitList));
    }

    public Result UpdateDetails(
        string name,
        ServicePackageScope scope,
        Money price,
        ServiceBillingCycle billingCycle,
        IEnumerable<string>? benefits)
    {
        var benefitList = benefits?.ToArray() ?? Array.Empty<string>();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
            return Result.Failure("Tên gói dịch vụ bắt buộc và tối đa 100 ký tự.");
        if (!Enum.IsDefined(scope) || !Enum.IsDefined(billingCycle))
            return Result.Failure("Phạm vi hoặc chu kỳ thanh toán không hợp lệ.");
        if (price is null)
            return Result.Failure("Giá gói dịch vụ không hợp lệ.");
        if (benefitList.Length > 50 ||
            benefitList.Any(item => string.IsNullOrWhiteSpace(item) || item.Length > 200))
            return Result.Failure("Quyền lợi gói dịch vụ không hợp lệ.");

        SetName(name.Trim());
        Scope = scope;
        Price = price;
        BillingCycle = billingCycle;
        _benefits.Clear();
        _benefits.AddRange(benefitList.Select(ServicePackageBenefit.Create));
        return Result.Success();
    }

    public Result SetActive(bool isActive)
    {
        IsActive = isActive;
        return Result.Success();
    }

    public bool AppliesToCompany =>
        Scope is ServicePackageScope.Company or ServicePackageScope.Both;

    public bool AppliesToSchool =>
        Scope is ServicePackageScope.School or ServicePackageScope.Both;
}

public sealed class ServicePackageBenefit
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Description { get; private set; } = string.Empty;

    private ServicePackageBenefit() { }

    private ServicePackageBenefit(string description) => Description = description.Trim();

    internal static ServicePackageBenefit Create(string description) => new(description);
}
