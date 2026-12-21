
namespace Mubrix.Compiler
{
    public class CompilerError
    {
        public string Code { get; }
        public string Phase { get; }
        public string Message { get; }
        public int Line { get; }
        public int Column { get; }

        public CompilerError(
            string code,
            string phase,
            string message,
            int line,
            int column)
        {
            Code = code;
            Phase = phase;
            Message = message;
            Line = line;
            Column = column;
        }

        public override string ToString()
        {
            return $"{Code}: {Message} " +
                   $"(Line {Line}, Column {Column})";
        }
    }
}
