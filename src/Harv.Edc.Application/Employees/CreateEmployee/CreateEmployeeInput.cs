using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Employees;

public sealed record CreateEmployeeInput(string EmployeeNumber, string Name, Guid? UserId = null)
    : IRequest<Result<CreateEmployeeResult>>;
