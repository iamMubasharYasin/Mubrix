
using Microsoft.AspNetCore.Mvc;
using Mubrix.Models;
using Mubrix.Services;

namespace Mubrix.Controllers
{
    [ApiController]
    [Route("api/compiler")]
    public class CompilerController : ControllerBase
    {
        private readonly CompilerService _compilerService;

        public CompilerController(
            CompilerService compilerService)
        {
            _compilerService = compilerService;
        }

        // =====================================
        // COMPILE AND EXECUTE PROGRAM
        // =====================================

        [HttpPost("compile")]
        [RequestSizeLimit(256_000)]
        public IActionResult Compile(
            [FromBody] CompilerRequest request)
        {
            var response =
                _compilerService.Compile(request);

            return Ok(response);
        }

        // =====================================
        // COMPILER INFORMATION
        // =====================================

        [HttpGet("info")]
        public IActionResult Info()
        {
            return Ok(new
            {
                Name = "Mubrix",

                Version = "1.0.0",

                Developer = "Mubashar Yasin",

                LanguageExtension = ".mbx",

                Architecture =
                    "Custom Assembly-Style Virtual Machine",

                TotalPhases = 7,

                Phases = new[]
                {
                    "Lexical Analysis",
                    "Syntax Analysis",
                    "Semantic Analysis",
                    "Intermediate Code Generation",
                    "Code Optimization",
                    "Target Code Generation",
                    "Execution"
                },

                DataTypes = new[]
                {
                    "number",
                    "fraction",
                    "text",
                    "logic"
                },

                Features = new[]
                {
                    "Variable Declaration",
                    "Arithmetic Operations",
                    "Relational Operations",
                    "Logical Operations",
                    "Conditional Statements",
                    "Repeat Loops",
                    "Text Concatenation",
                    "Scoped Symbol Table",
                    "Code Optimization",
                    "Runtime Diagnostics"
                },

                Status = "Available"
            });
        }
    }
}
