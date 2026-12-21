
namespace Mubrix.Compiler
{
    public class Symbol
    {
        public string Name { get; }
        public DataType Type { get; }
        public int Line { get; }
        public int Column { get; }
        public int ScopeLevel { get; }

        public Symbol(
            string name,
            DataType type,
            int line,
            int column,
            int scopeLevel)
        {
            Name = name;
            Type = type;
            Line = line;
            Column = column;
            ScopeLevel = scopeLevel;
        }

        public override string ToString()
        {
            return $"{Name} | {Type} | Scope: {ScopeLevel}";
        }
    }
}
