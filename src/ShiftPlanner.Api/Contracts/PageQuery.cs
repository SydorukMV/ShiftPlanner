using System.ComponentModel.DataAnnotations;

namespace ShiftPlanner.Api.Contracts;

public abstract class PageQuery
{
    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    [RegularExpression("^(asc|desc)$", ErrorMessage = "Напрям сортування має бути asc або desc.")]
    public string SortDirection { get; set; } = "asc";

    internal bool Descending => SortDirection == "desc";
}
