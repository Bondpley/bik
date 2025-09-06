using System;
using System.Collections.Generic;

namespace MiniLang
{
    public class Context
    {
        private static Random rng = new Random();
        private Dictionary<string, object> vars = new();
        private Dictionary<string, FunctionDefNode> funcs = new();

        private Dictionary<string, Library> libraries = new(); // <-- бібліотеки

        public bool ReturnFlag = false;
        public object ReturnValue = null;

        public Context Parent;

        public Context(Context parent = null)
        {
            Parent = parent;
        }

        // --- Змінні ---
        public object Get(string name)
        {
            if (vars.ContainsKey(name))
                return vars[name];
            if (Parent != null)
                return Parent.Get(name);
            throw new Exception($"Variable '{name}' not defined");
        }

        public void Set(string name, object val)
        {
            vars[name] = val;
        }

        // --- Функції ---
        public void SetFunc(string name, FunctionDefNode f)
        {
            funcs[name] = f;
        }

        public FunctionDefNode GetFunc(string name)
        {
            if (funcs.ContainsKey(name))
                return funcs[name];
            if (Parent != null)
                return Parent.GetFunc(name);
            return null;
        }

        // --- Бібліотеки ---
        public void AddLibrary(Library lib)
        {
            libraries[lib.Name] = lib;

            // Додаємо всі функції бібліотеки у глобальні змінні
            foreach (var f in lib.Functions)
            {
                Set(f.Key, f.Value);
            }
        }
        public void LoadLibrary(string name)
{
    string filePath = Path.Combine(AppContext.BaseDirectory, "Libs", name + ".bikpack");
    if (!File.Exists(filePath))
        throw new Exception($"Library {name} not found at {filePath}");

    var code = File.ReadAllText(filePath);
    var parser = new Parser(code);
    var program = parser.ParseProgram();

    foreach (var stmt in program)
        stmt.Eval(this);
}


        // --- Вбудовані функції ---
        public void AddBuiltIns()
        {

            // random(min,max)
            SetFunc("random", new BuiltinFunctionNode("random", (args) =>
            {
                if (args.Count != 2) throw new Exception("random(min, max) requires 2 arguments");
                double min = Convert.ToDouble(args[0]);
                double max = Convert.ToDouble(args[1]);
                return rng.Next((int)min, (int)max + 1);
            }));

            // input(prompt)
            SetFunc("input", new BuiltinFunctionNode("input", (args) =>
            {
                if (args.Count != 1) throw new Exception("input(prompt) requires 1 argument");
                Console.Write(args[0]?.ToString() ?? "");
                return Console.ReadLine() ?? "";
            }));

            // toNumber(x)
            SetFunc("toNumber", new BuiltinFunctionNode("toNumber", args =>
            {
                if (args.Count != 1) throw new Exception("toNumber expects 1 argument");
                var val = args[0];
                if (val is double d) return d;
                if (val is string s && double.TryParse(s, out var n)) return n;
                throw new Exception($"Cannot convert '{val}' to number");
            }));

            // length(container)
            SetFunc("length", new BuiltinFunctionNode("length", args =>
            {
                if (args.Count != 1) throw new Exception("length expects 1 argument");
                var v = args[0];
                if (v is string s) return (double)s.Length;
                if (v is List<object> list) return (double)list.Count;
                if (v is Dictionary<object, object> dict) return (double)dict.Count;
                throw new Exception("length supports string, array, dictionary");
            }));

            // get(container, index)
            SetFunc("get", new BuiltinFunctionNode("get", args =>
            {
                if (args.Count != 2) throw new Exception("get(container, index) requires 2 arguments");
                var container = args[0];
                var idx = args[1];

                if (container is List<object> list)
                {
                    if (!(idx is double)) throw new Exception("index must be a number");
                    int i = Convert.ToInt32((double)idx);
                    if (i < 0 || i >= list.Count) throw new Exception("index out of range");
                    return list[i];
                }

                if (container is Dictionary<object, object> dict)
                {
                    if (dict.ContainsKey(idx)) return dict[idx];
                    if (idx is double kd && dict.ContainsKey(kd.ToString())) return dict[kd.ToString()];
                    throw new Exception("Key not found in dictionary");
                }

                if (container is string str)
                {
                    if (!(idx is double)) throw new Exception("index must be a number");
                    int i = Convert.ToInt32((double)idx);
                    if (i < 0 || i >= str.Length) throw new Exception("index out of range");
                    return str[i].ToString();
                }

                throw new Exception("get: unsupported container type");
            }));

            // popFront(array)
            SetFunc("popFront", new BuiltinFunctionNode("popFront", args =>
            {
                if (args.Count != 1) throw new Exception("popFront expects 1 argument");
                if (args[0] is List<object> list)
                {
                    if (list.Count == 0) return null;
                    var v = list[0];
                    list.RemoveAt(0);
                    return v;
                }
                throw new Exception("popFront expects an array");
            }));

            // pushBack(array, value)
            SetFunc("pushBack", new BuiltinFunctionNode("pushBack", args =>
            {
                if (args.Count != 2) throw new Exception("pushBack expects 2 arguments");
                if (args[0] is List<object> list)
                {
                    list.Add(args[1]);
                    return null;
                }
                throw new Exception("pushBack expects an array as first argument");
            }));

            // clear() console
            SetFunc("clear", new BuiltinFunctionNode("clear", args =>
            {
                if (args.Count != 0) throw new Exception("clear expects 0 arguments");
                Console.Clear();
                return null;
            }));
            SetFunc("printRaw", new BuiltinFunctionNode("printRaw", args =>
            {
                if (args.Count != 1)
                    throw new Exception("printRaw(value) expects 1 argument");
                
                Console.Write(args[0]?.ToString());
                return null;
            }));

        }

        public bool HasReturnValue => ReturnFlag;
    }

    // --- Клас бібліотеки ---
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
}
