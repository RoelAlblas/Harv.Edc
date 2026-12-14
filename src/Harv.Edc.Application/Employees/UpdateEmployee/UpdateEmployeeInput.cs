using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Employees;

public sealed record UpdateEmployeeInput(Guid Id, string EmployeeNumber, string Name, Guid? UserId)
    : IRequest<Result<UpdateEmployeeResult>>;
