using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Employees;

namespace Harv.Edc.Api.Features.Employees;

public sealed record CreateEmployeeRequest(
    [property: NonBlank(ErrorMessage = "Employee number is required.")] string? EmployeeNumber,
    [property: NonBlank(ErrorMessage = "Name is required.")] string? Name,
    Guid? UserId = null);

public sealed record UpdateEmployeeRequest(
    [property: NonBlank(ErrorMessage = "Employee number is required.")] string? EmployeeNumber,
    [property: NonBlank(ErrorMessage = "Name is required.")] string? Name,
    Guid? UserId = null);

public static class EmployeeRequestMapper
{
    public static CreateEmployeeInput ToInput(this CreateEmployeeRequest request) =>
        new(request.EmployeeNumber!, request.Name!, request.UserId);

    public static UpdateEmployeeInput ToInput(this UpdateEmployeeRequest request, Guid id) =>
        new(id, request.EmployeeNumber!, request.Name!, request.UserId);
}
