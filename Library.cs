using MiniLang;

public class Library
{
    public string Name;
    public Dictionary<string, object> Functions = new();

    public Library(string name)
    {
        Name = name;
    }

    public void AddFunction(string name, Func<List<object>, object> func)
    {
        Functions[name] = new BuiltinFunctionNode(name, func);
    }
}
