namespace Core.Conversion;

public class Options
{
    public Options(bool camelCase, bool nullable)
    {
        this.CamelCase = camelCase;
        this.Nullable = nullable;
    }

    public bool CamelCase { get; private set; }
    public bool Nullable { get; private set; }
}
