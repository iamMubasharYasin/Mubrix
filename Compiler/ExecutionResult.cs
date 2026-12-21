
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    public class ExecutionResult
    {
        public bool Success { get; set; }

        public List<string> Output { get; set; } = new();

        public List<CompilerError> Errors { get; set; } = new();

        public Dictionary<string, object> Memory
        {
            get;
            set;
        } = new();

        public int ExecutedInstructions { get; set; }

        public double ExecutionTimeMs { get; set; }

        public bool Halted { get; set; }

        public string OutputText =>
            string.Join(
                System.Environment.NewLine,
                Output
            );
    }
}
