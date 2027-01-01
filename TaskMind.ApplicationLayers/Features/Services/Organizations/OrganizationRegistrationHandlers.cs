using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Organizations;

public sealed class OrganizationRegistrationHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<RegisterCompanyCommand, ServiceResult<Guid>>,
    IRequestHandler<RegisterSchoolCommand, ServiceResult<Guid>>,
    IRequestHandler<GetSchoolProfileQuery, ServiceResult<OrganizationRegistrationItem>>,
    IRequestHandler<ListCompanyRegistrationRequestsQuery, ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>>,
    IRequestHandler<ListSchoolRegistrationRequestsQuery, ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>>,
    IRequestHandler<DecideCompanyRegistrationCommand, ServiceResult>,
    IRequestHandler<DecideSchoolRegistrationCommand, ServiceResult>,
    IRequestHandler<UpdateSchoolInformationCommand, ServiceResult>
{
    public async Task<ServiceResult<Guid>> Handle(RegisterCompanyCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<Guid>.Unauthorized();
        if (!await IsActiveUserAsync(userId, ct))
            return ServiceResult<Guid>.Forbidden("Chỉ tài khoản người dùng đang hoạt động mới có thể đăng ký công ty.");
        if (await db.Companies.AnyAsync(company => company.TaxCode == command.TaxCode &&
                company.Status != EntityStatus.Deleted, ct))
            return ServiceResult<Guid>.Conflict("Mã số thuế đã được sử dụng.");

        var created = Company.Create(command.Name, command.TaxCode, command.Email,
            command.Phone, command.Address, userId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);

        db.Companies.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu đăng ký công ty.");
    }

    public async Task<ServiceResult<Guid>> Handle(RegisterSchoolCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<Guid>.Unauthorized();
        if (!await IsActiveUserAsync(userId, ct))
            return ServiceResult<Guid>.Forbidden("Chỉ tài khoản người dùng đang hoạt động mới có thể đăng ký trường.");

        var created = School.Register(command.Name, command.Field, command.Address,
            command.Email, command.Phone, userId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);

        db.Schools.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu đăng ký trường.");
    }

    public async Task<ServiceResult<OrganizationRegistrationItem>> Handle(
        GetSchoolProfileQuery query, CancellationToken ct)
    {
        var school = await db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId && item.Status == EntityStatus.Active && item.IsVerified, ct);
        return school is null
            ? ServiceResult<OrganizationRegistrationItem>.NotFound("Không tìm thấy trường đã xác minh.")
            : ServiceResult<OrganizationRegistrationItem>.Success(new OrganizationRegistrationItem(
                school.Id, school.SchoolName, school.Email, school.Phone, school.Status.ToString()));
    }

    public async Task<ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>> Handle(
        ListCompanyRegistrationRequestsQuery query, CancellationToken ct)
    {
        if (!await IsPlatformAdminAsync(ct))
            return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Forbidden();
        if (!TryGetStatus(query.Status, out var status, out var error))
            return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Failure(error);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var companies = db.Companies.AsNoTracking().Where(company =>
            status == null || company.Status == status.Value);
        var total = await companies.CountAsync(ct);
        var items = await companies.OrderBy(company => company.CreateAt)
            .Skip((page - 1) * size).Take(size)
            .Select(company => new OrganizationRegistrationItem(
                company.Id, company.CompanyName, company.Email, company.Phone, company.Status.ToString()))
            .ToArrayAsync(ct);
        return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Success(
            new Models.Results.PageResult<OrganizationRegistrationItem>(items, page, size, total));
    }

    public async Task<ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>> Handle(
        ListSchoolRegistrationRequestsQuery query, CancellationToken ct)
    {
        if (!await IsPlatformAdminAsync(ct))
            return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Forbidden();
        if (!TryGetStatus(query.Status, out var status, out var error))
            return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Failure(error);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var schools = db.Schools.AsNoTracking().Where(school =>
            status == null || school.Status == status.Value);
        var total = await schools.CountAsync(ct);
        var items = await schools.OrderBy(school => school.CreateAt)
            .Skip((page - 1) * size).Take(size)
            .Select(school => new OrganizationRegistrationItem(
                school.Id, school.SchoolName, school.Email, school.Phone, school.Status.ToString()))
            .ToArrayAsync(ct);
        return ServiceResult<Models.Results.PageResult<OrganizationRegistrationItem>>.Success(
            new Models.Results.PageResult<OrganizationRegistrationItem>(items, page, size, total));
    }

    public async Task<ServiceResult> Handle(DecideCompanyRegistrationCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var admin = await db.Admins.SingleOrDefaultAsync(
            item => item.Id == userId && item.Status == EntityStatus.Active, ct);
        if (admin is null)
            return ServiceResult.Forbidden();
        var company = await db.Companies.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.CompanyId, ct);
        if (company is null)
            return ServiceResult.NotFound("Không tìm thấy yêu cầu đăng ký công ty.");

        var result = command.Approve ? admin.ApproveCompany(company) : admin.RejectCompany(company);
        if (!result.IsSuccess)
            return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(DecideSchoolRegistrationCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var admin = await db.Admins.SingleOrDefaultAsync(
            item => item.Id == userId && item.Status == EntityStatus.Active, ct);
        if (admin is null)
            return ServiceResult.Forbidden();
        var school = await db.Schools.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null)
            return ServiceResult.NotFound("Không tìm thấy yêu cầu đăng ký trường.");

        var result = command.Approve ? admin.ApproveSchool(school) : admin.RejectSchool(school);
        if (!result.IsSuccess)
            return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(UpdateSchoolInformationCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var school = await db.Schools.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null)
            return ServiceResult.NotFound("Không tìm thấy trường.");

        var result = school.UpdateInformation(userId, command.Name, command.Field,
            command.Email, command.Phone, command.Address);
        if (!result.IsSuccess)
            return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<bool> IsActiveUserAsync(Guid userId, CancellationToken ct) =>
        await db.Users.AnyAsync(user => user.Id == userId && user.Status == EntityStatus.Active, ct);

    private async Task<bool> IsPlatformAdminAsync(CancellationToken ct) =>
        session.GetUserId() is { } userId && await db.Admins.AnyAsync(
            admin => admin.Id == userId && admin.Status == EntityStatus.Active, ct);

    private static bool TryGetStatus(string? value, out EntityStatus? status, out string error)
    {
        status = null;
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            status = EntityStatus.Pending;
            return true;
        }
        if (string.Equals(value, "all", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!Enum.TryParse(value, true, out EntityStatus parsed) || !Enum.IsDefined(parsed) ||
            parsed == EntityStatus.None)
        {
            error = "Trạng thái đăng ký không hợp lệ.";
            return false;
        }

        status = parsed;
        return true;
    }
}
