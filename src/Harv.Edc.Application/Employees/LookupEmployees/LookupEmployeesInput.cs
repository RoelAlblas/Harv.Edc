using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;

namespace Harv.Edc.Application.Employees;

public sealed record LookupEmployeesInput() : IRequest<Result<EmployeeLookupResult>>;
