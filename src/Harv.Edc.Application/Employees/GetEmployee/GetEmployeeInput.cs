using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Employees;

public sealed record GetEmployeeInput(Guid Id) : IRequest<Result<GetEmployeeResult>>;
