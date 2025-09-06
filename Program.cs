using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MiniLang
{
    // --- Node definitions (розширені, включно з Comparison, Logical, Unary)
    // (опущені тут — залишаються ті що були + нові вузли)

    public class ComparisonOpNode : Node
    {
        public string Op; public Node Left, Right;
        public ComparisonOpNode(string op, Node l, Node r) { Type = NodeType.BinaryOp; Op = op; Left = l; Right = r; }

        public override object Eval(Context ctx)
{
    var leftVal = Left.Eval(ctx);
    var rightVal = Right.Eval(ctx);

    // string + concatenation or string equality/inequality
    if (leftVal is string ls && rightVal is string rs)
    {
        if (Op == "+") return ls + rs;
        if (Op == "==") return ls == rs ? 1.0 : 0.0;
        if (Op == "!=") return ls != rs ? 1.0 : 0.0;
        throw new Exception($"Operator '{Op}' not supported for strings.");
    }

    // + operator for string concatenation if one side is string (keep existing behavior)
    if (Op == "+" && (leftVal is string || rightVal is string))
    {
        return (leftVal?.ToString() ?? "") + (rightVal?.ToString() ?? "");
    }

    // Numeric operations...
    if (leftVal is double lnum && rightVal is double rnum)
    {
        return Op switch
                {
                    "+" => lnum + rnum,
                    "-" => lnum - rnum,
                    "*" => lnum * rnum,
                    "/" => lnum / rnum,
                    "%" => lnum % rnum,
                    "==" => lnum == rnum ? 1.0 : 0.0,
                    "!=" => lnum != rnum ? 1.0 : 0.0,
                    "<" => lnum < rnum ? 1.0 : 0.0,
                    "<=" => lnum <= rnum ? 1.0 : 0.0,
                    ">" => lnum > rnum ? 1.0 : 0.0,
                    ">=" => lnum >= rnum ? 1.0 : 0.0,
                    _ => throw new Exception($"Unknown operator {Op}")
                };
    }

    throw new Exception($"Binary operation '{Op}' supports only numbers or strings.");
}




    }

    public class LogicalOpNode : Node
    {
        public string Op; public Node Left, Right;
        public LogicalOpNode(string op, Node l, Node r) { Type = NodeType.BinaryOp; Op = op; Left = l; Right = r; }
        public override object Eval(Context ctx)
        {
            double a = ToBool(Left.Eval(ctx)), b = ToBool(Right.Eval(ctx));
            return Op switch
            {
                "&&" => (a != 0 && b != 0) ? 1.0 : 0.0,
                "||" => (a != 0 || b != 0) ? 1.0 : 0.0,
                _ => throw new Exception($"Unknown logical {Op}")
            };
        }
        private double ToBool(object o) => (o is double d && d != 0) ? 1.0 : 0.0;
    }

    public class UnaryOpNode : Node
    {
        public string Op; public Node Expr;
        public UnaryOpNode(string op, Node expr) { Type = NodeType.BinaryOp; Op = op; Expr = expr; }
        public override object Eval(Context ctx)
        {
            if (Op == "!") return ToBool(Expr.Eval(ctx)) == 0.0 ? 1.0 : 0.0;
            if (Op == "-")
            {
                var v = Expr.Eval(ctx);
                if (v is double d) return -d;
            }
            throw new Exception($"Invalid unary op {Op}");
        }
        private double ToBool(object o) => (o is double d && d != 0) ? 1.0 : 0.0;
    }

    // --- Основні вузли залишаються без змін (Number, String, Variable, BinaryOp, Assignment, Print, Block, If, While, FunctionDef, Call, Return, Array, Dictionary)

    // --- Тепер ЛЕКСЕР

    public enum TokenType { Number, String, Identifier, Symbol, EOF }
    public class Token { public TokenType Type; public string Text; public Token(TokenType t, string txt) { Type = t; Text = txt; } }
    public class Lexer
    {
        private string src; private int pos;
        public Lexer(string s) { src = s; pos = 0; }
        private char Curr => pos < src.Length ? src[pos] : '\0';
        private void Next() => pos++;
        public Token NextToken()
        {
            while (char.IsWhiteSpace(Curr)) Next();

            if (Curr == '\0') return new Token(TokenType.EOF, "");
            if (char.IsLetter(Curr) || Curr == '_')
            {
                var start = pos;
                while (char.IsLetterOrDigit(Curr) || Curr == '_') Next();
                var txt = src[start..pos];
                return new Token(TokenType.Identifier, txt);
            }
            if (char.IsDigit(Curr))
            {
                var start = pos;
                while (char.IsDigit(Curr) || Curr == '.') Next();
                return new Token(TokenType.Number, src[start..pos]);
            }
            if (Curr == '"' || Curr == '\'')
            {
                var quote = Curr; Next(); var start = pos;
                while (Curr != quote && Curr != '\0') Next();
                var str = src[start..pos]; Next();
                return new Token(TokenType.String, str);
            }

            // Symbols multi-character first
            foreach (var s in new[] { "==", "!=", "<=", ">=", "&&", "||" })
            {
                if (src.Substring(pos).StartsWith(s)) { pos += s.Length; return new Token(TokenType.Symbol, s); }
            }
            // single symbol
            var c = Curr; Next();
            var syms = new[] { "+","-","*","/","%","(",")","{","}","[","]",",",";","=","<",">","!","?" ,":"};
            if (syms.Contains(c.ToString())) return new Token(TokenType.Symbol, c.ToString());
            throw new Exception($"Unknown char {c}");
        }
    }

    // --- ПАРСЕР: Recursive Descent

    public class Parser
    {
        private Lexer lexer;
        private Token curr;
        private void Next() => curr = lexer.NextToken();
        private bool Match(string s)
        {
            if (curr.Text == s)
            {
                Next();
                return true;
            }
            return false;
        }

        private bool Check(TokenType t, string txt = null) => curr.Type == t && (txt == null || curr.Text == txt);

        private bool IsKeyword(string keyword) =>
            curr.Type == TokenType.Identifier && curr.Text == keyword;
        public Parser(string src)
        {
            lexer = new Lexer(src);
            Next();
        }

        public List<Node> ParseProgram()
        {
            var list = new List<Node>();
            while (curr.Type != TokenType.EOF)
            {
                list.Add(ParseStatement());
                Match(";");
            }
            return list;
        }

        private Node ParseStatement()
        {
            if (IsKeyword("let")) return ParseLet();
            if (IsKeyword("print")) return ParsePrint();
            if (IsKeyword("function")) return ParseFunction();
            if (IsKeyword("return")) return ParseReturn();
            if (IsKeyword("if")) return ParseIf();
            if (IsKeyword("while")) return ParseWhile();
            if (IsKeyword("for")) return ParseFor();
            if (IsKeyword("import")) return ParseImport();
            return ParseExpression();
        }

       private Node ParseLet()
{
    Next();

    if (curr.Type != TokenType.Identifier)
        throw new Exception("Expected variable name after 'let'");

    var name = curr.Text;
    Next();

    if (!Match("="))
        throw new Exception("Expected '=' in let assignment");

    var expr = ParseExpression();
    return new AssignmentNode(name, expr);
}


private Node ParseFunction()
{
    Next(); 
    var name = curr.Text; 
    Next();
    Match("(");
    var parameters = new List<string>();
    if (!Check(TokenType.Symbol, ")"))
    {
        do
        {
            parameters.Add(curr.Text);
            Next();
        } while (parameters.Count < 16 && Match(","));
    }
    Match(")");
    var body = ParseBlock();
    return new FunctionDefNode(name, parameters, body);
}

private Node ParseFunctionCall()
{
    var name = curr.Text;
    Next();
    Match("(");
    var args = new List<Node>();
    if (!Check(TokenType.Symbol, ")"))
    {
        do
        {
            if (args.Count >= 16) break;
            args.Add(ParseExpression());
        } while (Match(","));
    }
    Match(")");
    return new FunctionCallNode(name, args);
}


        private Node ParsePrint()
        {
            Next(); Match("(");
            var expr = ParseExpression();
            Match(")");
            return new PrintNode(expr);
        }

        private Node ParseReturn()
        {
            Next();
            var expr = ParseExpression();
            return new ReturnNode(expr);
        }

        private Node ParseIf()
        {
            Next(); Match("(");
            var cond = ParseExpression();
            Match(")");
            var thenB = ParseBlock();
            BlockNode elseB = null;
            if (Check(TokenType.Identifier, "else"))
            {
                Next();
                elseB = ParseBlock();
            }
            return new IfNode(cond, thenB, elseB);
        }

        private Node ParseWhile()
        {
            Next(); Match("(");
            var cond = ParseExpression();
            Match(")");
            var body = ParseBlock();
            return new WhileNode(cond, body);
        }

        private BlockNode ParseBlock()
        {
            Match("{");
            var stmts = new List<Node>();
            while (!Check(TokenType.Symbol, "}"))
            {
                stmts.Add(ParseStatement());
                Match(";");
            }
            Match("}");
            return new BlockNode(stmts);
        }
        private Node ParseImport()
{
    Next(); // skip 'import'
    Match("(");
    if (curr.Type != TokenType.String)
        throw new Exception("import() expects a string argument");
    string libName = curr.Text;
    Next();
    Match(")");
    return new ImportNode(libName);
}


        // --- Вирази

        private Node ParseExpression()
        {
            var node = ParseLogicalOr();

            if (Check(TokenType.Symbol, "="))
            {
                Next();
                var right = ParseExpression();
                if (node is VariableNode varNode)
                    return new AssignmentNode(varNode.Name, right);
                throw new Exception($"Left side of assignment must be variable at line");
            }

            return node;
        }


        private Node ParseLogicalOr()
        {
            var node = ParseLogicalAnd();
            while (Match("||")) node = new LogicalOpNode("||", node, ParseLogicalAnd());
            return node;
        }

        private Node ParseLogicalAnd()
        {
            var node = ParseEquality();
            while (Match("&&")) node = new LogicalOpNode("&&", node, ParseEquality());
            return node;
        }

        private Node ParseFor()
{
    Next(); // skip 'for'
    Match("(");

    Node init = null, cond = null, incr = null;

    // ініціалізація
    if (!Check(TokenType.Symbol, ";"))
        init = ParseStatement();
    Match(";");

    // умова
    if (!Check(TokenType.Symbol, ";"))
        cond = ParseExpression();
    Match(";");

    // інкремент
    if (!Check(TokenType.Symbol, ")"))
        incr = ParseExpression();
    Match(")");

    var body = ParseBlock();
    return new ForNode(init, cond, incr, body);
}


        private Node ParseEquality()
        {
            var node = ParseComparison();
            while (Check(TokenType.Symbol, "==") || Check(TokenType.Symbol, "!="))
            {
                var op = curr.Text; Next();
                node = new ComparisonOpNode(op, node, ParseComparison());
            }
            return node;
        }

        private Node ParseComparison()
{
    var node = ParseTerm();
    while (Check(TokenType.Symbol, "<") || Check(TokenType.Symbol, ">")
        || Check(TokenType.Symbol, "<=") || Check(TokenType.Symbol, ">="))
    {
        var op = curr.Text;
        Next();
        var right = ParseTerm();
        node = new ComparisonOpNode(op, node, right);
    }
    return node;
}


        private Node ParseTerm()
        {
            var node = ParseFactor();
            while (Check(TokenType.Symbol, "+") || Check(TokenType.Symbol, "-"))
            {
                var op = curr.Text; Next();
                node = new BinaryOpNode(op, node, ParseFactor());
            }
            return node;
        }

        private Node ParseFactor()
        {
            var node = ParseUnary();
            while (Check(TokenType.Symbol, "*") || Check(TokenType.Symbol, "/") || Check(TokenType.Symbol, "%"))
            {
                var op = curr.Text; Next();
                node = new BinaryOpNode(op, node, ParseUnary());
            }
            return node;
        }

        private Node ParseUnary()
        {
            if (Check(TokenType.Symbol, "!") || Check(TokenType.Symbol, "-"))
            {
                var op = curr.Text; Next();
                return new UnaryOpNode(op, ParseUnary());
            }
            return ParsePrimary();
        }

        private Node ParsePrimary()
{
    if (Check(TokenType.Number))
    {
        var num = double.Parse(curr.Text); 
        Next();
        return new NumberNode(num);
    }

    if (Check(TokenType.String))
    {
        var str = curr.Text; 
        Next();
        return new StringNode(str);
    }

    if (Match("("))
    {
        var expr = ParseExpression();
        Match(")");
        return expr;
    }

    if (Check(TokenType.Symbol, "["))
    {
        Next();
        var items = new List<Node>();
        if (!Check(TokenType.Symbol, "]"))
        {
            do 
            { 
                items.Add(ParseExpression()); 
            } while (Match(","));
        }
        Match("]");
        return new ArrayNode(items);
    }

    if (Check(TokenType.Symbol, "{"))
    {
        Next();
        var dict = new Dictionary<string, Node>();
        if (!Check(TokenType.Symbol, "}"))
        {
            do
            {
                var key = curr.Text; 
                Next();
                Match(":");
                var val = ParseExpression();
                dict[key] = val;
            } while (Match(","));
        }
        Match("}");
        return new DictionaryNode(dict);
    }

    if (curr.Type == TokenType.Identifier)
    {
        var id = curr.Text; 
        Next();

        if (Match("("))
        {
            var args = new List<Node>();
            if (!Check(TokenType.Symbol, ")"))
            {
                do
                {
                    if (args.Count >= 16) 
                        throw new Exception("Function cannot have more than 16 arguments");
                    args.Add(ParseExpression());
                } while (Match(","));
            }
            Match(")");
            return new FunctionCallNode(id, args);
        }

        return new VariableNode(id);
    }

    throw new Exception($"Unexpected token: {curr.Text}");
}

    }

    // --- Програма + REPL

    class Program
    {
        static void EvalProgram(string src)
        {
            var parser = new Parser(src);
            var program = parser.ParseProgram();
            var ctx = new Context();
            ctx.AddBuiltIns();

            foreach (var stmt in program)
            {
                stmt.Eval(ctx);
                if (ctx.ReturnFlag) break;
            }
        }

        static void Main()
{
    Console.WriteLine("MiniLang. Choose mode: 'repl' or 'file'");
    Console.Write("Mode: ");
    var mode = Console.ReadLine()?.Trim().ToLower();

    if (mode == "file")
    {
        string progsDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Progs");
        progsDir = Path.GetFullPath(progsDir);

        if (!Directory.Exists(progsDir))
        {
            Console.WriteLine($"Directory not found: {progsDir}");
            return;
        }

        Console.WriteLine("Available files in 'Progs':");
        var files = Directory.GetFiles(progsDir, "*.bik");
        for (int i = 0; i < files.Length; i++)
        {
            Console.WriteLine($"{i + 1}. {Path.GetFileName(files[i])}");
        }

        Console.Write("Enter file number or name: ");
        var input = Console.ReadLine()?.Trim();

        string filePath = null;
        if (int.TryParse(input, out int index) && index >= 1 && index <= files.Length)
        {
            filePath = files[index - 1];
        }
        else
        {
            var candidate = Path.Combine(progsDir, input);
            if (File.Exists(candidate))
                filePath = candidate;
        }

        if (filePath == null || !File.Exists(filePath))
        {
            Console.WriteLine("File not found.");
            return;
        }

        try
        {
            var code = File.ReadAllText(filePath);
            EvalProgram(code);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }
    else if (mode == "repl")
    {
        Console.WriteLine("MiniLang REPL. Type 'exit' to quit.");
        List<string> codeLines = new List<string>();

        while (true)
        {
            Console.Write(">>> ");
            var line = Console.ReadLine();

            if (line.Trim() == "exit") break;

            if (string.IsNullOrWhiteSpace(line))
            {
                if (codeLines.Count == 0)
                    continue;

                var codeBlock = string.Join("\n", codeLines);
                try
                {
                    EvalProgram(codeBlock);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error: " + ex.Message);
                }
                codeLines.Clear();
            }
            else
            {
                codeLines.Add(line);
            }
        }
    }
    else
    {
        Console.WriteLine("Unknown mode. Use 'repl' or 'file'.");
    }
}


    }
}
