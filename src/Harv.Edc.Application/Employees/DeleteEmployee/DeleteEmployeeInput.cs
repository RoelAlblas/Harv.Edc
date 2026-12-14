using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Employees;

public sealed record DeleteEmployeeInput(Guid Id) : IRequest<Result<DeleteEmployeeResult>>;
