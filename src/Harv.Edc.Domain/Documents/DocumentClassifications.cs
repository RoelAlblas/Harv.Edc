namespace Harv.Edc.Domain.Documents;

/// <summary>
/// The controlled list of document classifications (ISO 9001 §7.5 document
/// types). Documents may only use values from <see cref="All"/>.
/// </summary>
public static class DocumentClassifications
{
    public const string Internal = "Internal";
    public const string Policy = "Policy";
    public const string Manual = "Manual";
    public const string Procedure = "Procedure";
    public const string WorkInstruction = "Work Instruction";
    public const string Form = "Form";
    public const string Template = "Template";
    public const string Specification = "Specification";
    public const string Record = "Record";
    public const string Drawing = "Drawing";
    public const string Other = "Other";

    public static IReadOnlyList<string> All { get; } =
    [
        Internal, Policy, Manual, Procedure, WorkInstruction, Form,
        Template, Specification, Record, Drawing, Other
    ];

    public static bool IsValid(string? value) =>
        value is not null && All.Contains(value, StringComparer.Ordinal);
}
