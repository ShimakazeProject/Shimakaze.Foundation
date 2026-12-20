namespace Shimakaze.Foundation.Windowing.Example;

internal sealed class CheckItem(string id, string category, string title)
{
    public string Id { get; } = id;
    public string Category { get; } = category;
    public string Title { get; } = title;
    public CheckStatus Status { get; set; }
    public string Note { get; set; } = string.Empty;
}