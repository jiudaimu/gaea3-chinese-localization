using System.Reflection;
using System.Windows.Controls;
using System.Windows.Threading;

internal static partial class Gaea3Localization
{
    private static void QueueNodeSearch(TextBox input)
    {
        var query = input.Text.Trim();
        if (query.Length == 0 || !query.Any(c => c >= '\u3400' && c <= '\u9fff') ||
            Ancestor(input, "SearchBase") is not ContextMenu popup) return;

        // Run after Gaea's TextChanged handler. A pending IME update must never
        // replace the results of a newer query or reopen a closed menu.
        input.Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
        {
            if (!popup.IsOpen || input.Text.Trim() != query) return;
            try { SearchByLabel(popup, query); }
            catch (Exception ex) { WriteLog("node-search-error.txt", ex.GetBaseException().GetType().Name); }
        }));
    }

    // These members belong to the pinned 3.0.0.3000 search popup. Resolve each
    // candidate through the active manager, including its edition/port filters.
    private static void SearchByLabel(ContextMenu popup, string query)
    {
        var manager = Property(popup,"Manager");
        if (manager?.GetType().Name != "NodeSearchManager") return;
        var type = popup.GetType();
        var context = type.GetMethod("CreateContext",InstanceMembers)?.Invoke(popup,null);
        var search = manager.GetType().GetMethod("Search",InstanceMembers);
        var results = type.GetField("results",InstanceMembers);
        var clear = type.GetMethod("ClearSearchList",InstanceMembers);
        var populate = type.GetMethod("PopulateItems",InstanceMembers);
        var itemType = results?.FieldType.GetElementType();
        if (context == null || search == null || results == null || itemType == null || clear == null || populate == null) return;
        var candidates = NodeNames.Where(pair => pair.Value.Contains(query,StringComparison.OrdinalIgnoreCase))
            .OrderBy(pair => pair.Value.StartsWith(query + "（",StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(pair => pair.Value.Length - pair.Key.Length);
        var matches = new List<object>();
        foreach (var pair in candidates)
        {
            if (search.Invoke(manager,new[] { pair.Key, context }) is not Array found) continue;
            foreach (var item in found)
            {
                if (Property(item,"Type")?.ToString() != "Nodes" || Property(item,"Name") as string != pair.Key) continue;
                matches.Add(item);
                break;
            }
        }
        if (matches.Count == 0) return;
        var native = Array.CreateInstance(itemType, matches.Count);
        for (var i = 0; i < matches.Count; i++) native.SetValue(matches[i],i);
        clear.Invoke(popup,null);
        results.SetValue(popup,native);
        populate.Invoke(popup,new object[] { native });
    }
}
