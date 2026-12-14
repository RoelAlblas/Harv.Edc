using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.Application.Documents;

public sealed record DeleteDocumentInput(Guid Id) : IRequest<Result<DeleteDocumentResult>>;
