namespace gc.app.models.famous;

public class ValueReplacementFilter
{
    public string Title { get; set; }
    public List<ValueReplacementFilterProp>? Props { get; set; }

    public ValueReplacementFilter()
    {
        Title = "";
        Props = new List<ValueReplacementFilterProp>();
    }

    public static ValueReplacementFilter Create(string title, List<ValueReplacementFilterProp> props)
    {
        return new ValueReplacementFilter
        {
            Title = title,
            Props = props
        };
    }

    public bool ReplaceValue(string propName, object newValue)
    {
        try
        {
            var prop = GetProp(propName);
            prop.ReplaceValue(newValue);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public bool HasProp(string propName)
    {
        return Props!.Exists(p => p.PropName.ToLower() == propName.ToLower());
    }

    public ValueReplacementFilterProp GetProp(string propName)
    {
        if (!HasProp(propName)) throw new ArgumentException($"{propName} is not a replaceable property!");
        return Props!.Find(p => p.PropName == propName.ToLower())!;
    }
}

public class ValueReplacementFilterProp
{
    public string PropName { get; set; }
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
    public bool IsReplaceable { get; set; }
    public bool HasReplacement { get; set; }
    public object? ReplacementValue { get; set; }

    public ValueReplacementFilterProp()
    {
        PropName = "";
        IsPublic = false;
        IsReplaceable = false;
        HasReplacement = false;
    }

    public static ValueReplacementFilterProp Create(string propName, string description = "",
        bool isPublic = false, bool isReplaceable = false, bool hasReplacement = false)
    {
        return new ValueReplacementFilterProp
        {
            PropName = propName,
            Description = description,
            IsPublic = isPublic,
            IsReplaceable = isReplaceable,
            HasReplacement = hasReplacement
        };
    }

    public void ReplaceValue(object newValue)
    {
        if (!IsReplaceable) throw new ArgumentException($"{PropName} is not a replaceable property!");
        ReplacementValue = newValue;
    }
}
