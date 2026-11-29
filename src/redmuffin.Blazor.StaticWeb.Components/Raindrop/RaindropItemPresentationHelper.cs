using redmuffin.Blazor.StaticWeb.Common.Raindrop;

namespace redmuffin.Blazor.StaticWeb.Components.Raindrop;

public static class RaindropItemPresentationHelper
{
    public static string DisplayTitle(RaindropItem item)
    {
        return string.IsNullOrEmpty(item.Title) ? "No Title Available" : item.Title;
    }

    public static string DisplayExcerpt(RaindropItem item)
    {
        return item.Excerpt switch
        {
            null or "" => "No Excerpt Available",
            { Length: > 250 } => string.Concat(item.Excerpt[..250], "..."),
            _ => item.Excerpt,
        };
    }
}
