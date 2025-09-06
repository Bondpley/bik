namespace MiniLang
{
    public enum NodeType { For, Number, String, Variable, BinaryOp, Assignment, Print, Block, If, While, FunctionDef, FunctionCall, Return, Array, Dictionary }

    public abstract class Node
    {
        public NodeType Type;
        public abstract object Eval(Context ctx);
    }

    public class NumberNode : Node
    {
        public double Value;
        public NumberNode(double v) { Type = NodeType.Number; Value = v; }
        public override object Eval(Context ctx) => Value;
    }

    public class ImportNode : Node
{
    public string LibraryName;
    public ImportNode(string libName)
    {
        Type = NodeType.FunctionCall; // або NodeType.Import
        LibraryName = libName;
    }

    public override object Eval(Context ctx)
    {
        ctx.LoadLibrary(LibraryName);
        return null;
    }
}


    public class StringNode : Node
    {
        public string Value;
        public StringNode(string v) { Type = NodeType.String; Value = v; }
        public override object Eval(Context ctx) => Value;
    }

    public class VariableNode : Node
    {
        public string Name;
        public VariableNode(string name) { Type = NodeType.Variable; Name = name; }
        public override object Eval(Context ctx) => ctx.Get(Name);
    }

    public class BinaryOpNode : Node
    {
        public string Op;
        public Node Left, Right;
        public BinaryOpNode(string op, Node left, Node right)
        {
            Type = NodeType.BinaryOp;
            Op = op;
            Left = left;
            Right = right;
        }
        public class ComparisonOpNode : Node
        {
            public string Op;
            public Node Left, Right;

            public ComparisonOpNode(string op, Node l, Node r)
            {
                Type = NodeType.BinaryOp;
                Op = op;
                Left = l;
                Right = r;
            }

            public override object Eval(Context ctx)
            {
                var a = Left.Eval(ctx);
                var b = Right.Eval(ctx);

                if (a is double ad && b is double bd)
                {
                    return Op switch
                    {
                        "==" => ad == bd ? 1.0 : 0.0,
                        "!=" => ad != bd ? 1.0 : 0.0,
                        "<" => ad < bd ? 1.0 : 0.0,
                        "<=" => ad <= bd ? 1.0 : 0.0,
                        ">" => ad > bd ? 1.0 : 0.0,
                        ">=" => ad >= bd ? 1.0 : 0.0,
                        _ => throw new Exception($"Unknown comparison operator '{Op}'")
                    };
                }

                throw new Exception("Comparison only supports numbers.");
            }
        }


        public override object Eval(Context ctx)
{
    var leftVal = Left.Eval(ctx);
    var rightVal = Right.Eval(ctx);

    if (leftVal is double lnum && rightVal is double rnum)
    {
        switch (Op)
        {
            case "+": return lnum + rnum;
            case "-": return lnum - rnum;
            case "*": return lnum * rnum;
            case "/": return lnum / rnum;
            case "%": return lnum % rnum;

            case "==": return lnum == rnum ? 1.0 : 0.0;
            case "!=": return lnum != rnum ? 1.0 : 0.0;
            case "<":  return lnum <  rnum ? 1.0 : 0.0;
            case "<=": return lnum <= rnum ? 1.0 : 0.0;
            case ">":  return lnum >  rnum ? 1.0 : 0.0;
            case ">=": return lnum >= rnum ? 1.0 : 0.0;

            default: throw new Exception($"Unknown operator {Op}");
        }
    }

    if (Op == "+")
    {
        return (leftVal?.ToString() ?? "") + (rightVal?.ToString() ?? "");
    }

    throw new Exception($"Unsupported operator {Op} for operand types {leftVal?.GetType().Name} and {rightVal?.GetType().Name}");
}




    }

    public class AssignmentNode : Node
    {
        public string VariableName;
        public Node Expression;
        public AssignmentNode(string varName, Node expr)
        {
            Type = NodeType.Assignment;
            VariableName = varName;
            Expression = expr;
        }
        public override object Eval(Context ctx)
        {
            var val = Expression.Eval(ctx);
            ctx.Set(VariableName, val);
            return val;
        }
    }

    public class PrintNode : Node
    {
        public Node Expression;
        public PrintNode(Node expr)
        {
            Type = NodeType.Print;
            Expression = expr;
        }
        public override object Eval(Context ctx)
        {
            var val = Expression.Eval(ctx);
            Console.WriteLine(val);
            return null;
        }
    }

    public class BlockNode : Node
    {
        public List<Node> Statements = new List<Node>();
        public BlockNode(List<Node> stmts)
        {
            Type = NodeType.Block;
            Statements = stmts;
        }
        public override object Eval(Context ctx)
        {
            object result = null;
            foreach (var stmt in Statements)
            {
                result = stmt.Eval(ctx);
                // Можна додати перевірку на Return для виходу раніше
            }
            return result;
        }
    }

    public class IfNode : Node
    {
        public Node Condition;
        public Node ThenBlock;
        public Node ElseBlock; // може бути null
        public IfNode(Node cond, Node thenBlk, Node elseBlk = null)
        {
            Type = NodeType.If;
            Condition = cond;
            ThenBlock = thenBlk;
            ElseBlock = elseBlk;
        }
        public override object Eval(Context ctx)
        {
            var cond = Condition.Eval(ctx);
            if (IsTrue(cond))
                return ThenBlock.Eval(ctx);
            else if (ElseBlock != null)
                return ElseBlock.Eval(ctx);
            return null;
        }

        private bool IsTrue(object val)
        {
            if (val is bool b) return b;
            if (val is double d) return d != 0;
            if (val != null) return true;
            return false;
        }
    }

    public class WhileNode : Node
    {
        public Node Condition;
        public Node Body;
        public WhileNode(Node cond, Node body)
        {
            Type = NodeType.While;
            Condition = cond;
            Body = body;
        }
        public override object Eval(Context ctx)
        {
            object result = null;
            while (IsTrue(Condition.Eval(ctx)))
            {
                result = Body.Eval(ctx);
                // Можна додати підтримку break/return
            }
            return result;
        }
        private bool IsTrue(object val)
        {
            if (val is bool b) return b;
            if (val is double d) return d != 0;
            if (val != null) return true;
            return false;
        }
    }

    public class FunctionDefNode : Node
    {
        public string Name;
        public List<string> Parameters;
        public Node Body;
        public FunctionDefNode(string name, List<string> parameters, Node body)
        {
            Type = NodeType.FunctionDef;
            Name = name;
            Parameters = parameters;
            Body = body;
        }
        public override object Eval(Context ctx)
        {
            ctx.SetFunc(Name, this);
            return null;
        }
    }

    public class FunctionCallNode : Node
    {
        public string FunctionName;
        public List<Node> Arguments;
        public FunctionCallNode(string functionName, List<Node> args)
        {
            Type = NodeType.FunctionCall;
            FunctionName = functionName;
            Arguments = args;
        }
        public override object Eval(Context ctx)
{
    var func = ctx.GetFunc(FunctionName);
    if (func == null)
        throw new Exception($"Function {FunctionName} not found");

    if (func is BuiltinFunctionNode builtin)
    {
        var args = Arguments.Select(a => a.Eval(ctx)).ToList();
        return builtin.Call(args);
    }

    var newCtx = new Context(ctx);

    if (Arguments.Count != func.Parameters.Count)
        throw new Exception("Argument count mismatch");

    for (int i = 0; i < Arguments.Count; i++)
    {
        var argVal = Arguments[i].Eval(ctx);
        newCtx.Set(func.Parameters[i], argVal);
    }

    try
    {
        return func.Body.Eval(newCtx);
    }
    catch (ReturnException re)
    {
        return re.Value;
    }
}

    }

    public class ReturnNode : Node
    {
        public Node Expression;
        public ReturnNode(Node expr)
        {
            Type = NodeType.Return;
            Expression = expr;
        }
        public override object Eval(Context ctx)
        {
            var val = Expression.Eval(ctx);
            throw new ReturnException(val);
        }
    }

    public class ArrayNode : Node
    {
        public List<Node> Elements;
        public ArrayNode(List<Node> elements)
        {
            Type = NodeType.Array;
            Elements = elements;
        }
        public override object Eval(Context ctx)
        {
            var list = new List<object>();
            foreach (var el in Elements)
            {
                list.Add(el.Eval(ctx));
            }
            return list;
        }
    }

    public class BuiltinFunctionNode : FunctionDefNode
{
    private Func<List<object>, object> Impl;

    public BuiltinFunctionNode(string name, Func<List<object>, object> impl)
        : base(name, new List<string>(), null)
    {
        Impl = impl;
    }

    public override object Eval(Context ctx) => null;

    public object Call(List<object> args) => Impl(args);
}


    public class DictionaryNode : Node
    {
        public Dictionary<string, Node> Pairs;
        public DictionaryNode(Dictionary<string, Node> pairs)
        {
            Type = NodeType.Dictionary;
            Pairs = pairs;
        }
        public override object Eval(Context ctx)
        {
            var dict = new Dictionary<object, object>();
            foreach (var pair in Pairs)
            {
                var key = pair.Key;
                var val = pair.Value.Eval(ctx);
                dict[key] = val;
            }
            return dict;
        }
    }


    public class ReturnException : Exception
    {
        public object Value;
        public ReturnException(object value)
        {
            Value = value;
        }
    }
    public class ForNode : Node
{
    public Node Init;
    public Node Condition;
    public Node Increment;
    public Node Body;

    public ForNode(Node init, Node cond, Node incr, Node body)
    {
        Type = NodeType.For;
        Init = init;
        Condition = cond;
        Increment = incr;
        Body = body;
    }

    public override object Eval(Context ctx)
    {
        Init?.Eval(ctx);
        object result = null;

        while (IsTrue(Condition.Eval(ctx)))
        {
            try
            {
                result = Body.Eval(ctx);
            }
            catch (ReturnException re)
            {
                throw re;
            }

            Increment?.Eval(ctx);
        }

        return result;
    }

    private bool IsTrue(object val)
    {
        if (val is bool b) return b;
        if (val is double d) return d != 0;
        return val != null;
    }
}

}
