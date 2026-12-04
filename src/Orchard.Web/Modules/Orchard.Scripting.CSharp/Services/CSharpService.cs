using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Delegate = System.Delegate;

namespace Orchard.Scripting.CSharp.Services
{
    /// <summary>
    /// Evaluates C# scripts with the Roslyn scripting API (replaces the Mono.CSharp evaluator).
    /// Each call is a new submission that continues the previous state, so variables declared by
    /// <see cref="SetParameter"/> and <see cref="SetFunction"/> are visible to the next scripts.
    /// </summary>
    public class CSharpService : ICSharpService
    {
        private ScriptState<object> _state;
        private ScriptOptions _options;

        /// <summary>
        /// Values shared with the scripts through the <c>dictionary</c> global variable.
        /// </summary>
        public IDictionary<string, dynamic> Dictionary { get; private set; }

        public void SetParameter(string name, object value)
        {
            DemandCompiler();

            Dictionary[name] = value;
            Execute(string.Format("dynamic {0} = dictionary[\"{0}\"];", name));
        }

        public void SetFunction(string name, Delegate value)
        {
            DemandCompiler();

            Dictionary[name] = value;
            Execute(string.Format("dynamic {0} = dictionary[\"{0}\"];", name));
        }

        public void Run(string script)
        {
            DemandCompiler();

            Execute(script);
        }

        public object Evaluate(string script)
        {
            DemandCompiler();

            return Execute(script);
        }

        private object Execute(string code)
        {
            _state = _state == null
                ? CSharpScript.RunAsync(code, _options, new CSharpScriptGlobals { dictionary = Dictionary }, typeof(CSharpScriptGlobals)).GetAwaiter().GetResult()
                : _state.ContinueWithAsync(code, _options).GetAwaiter().GetResult();

            return _state.ReturnValue;
        }

        private void DemandCompiler()
        {
            if (_options != null)
            {
                return;
            }

            Dictionary = new Dictionary<string, dynamic>();
            _options = ScriptOptions.Default
                .AddReferences(
                    typeof(object).Assembly,
                    typeof(System.Linq.Enumerable).Assembly,
                    typeof(Microsoft.CSharp.RuntimeBinder.Binder).Assembly,
                    typeof(IDependency).Assembly)
                .AddImports("System", "System.Collections.Generic", "System.Linq");
        }
    }

    /// <summary>
    /// Global variables of the C# scripts.
    /// </summary>
    public class CSharpScriptGlobals
    {
        // Lower case to keep the variable name used by the existing scripts.
        public IDictionary<string, dynamic> dictionary { get; set; }
    }
}
