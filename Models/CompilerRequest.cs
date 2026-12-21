
namespace Mubrix.Models
{
    public class CompilerRequest
    {
        public string SourceCode { get; set; } = string.Empty;

        public bool Optimize { get; set; } = true;

        public bool Execute { get; set; } = true;
    }
}
