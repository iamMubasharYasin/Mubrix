
using System;
using System.Collections.Generic;

namespace Mubrix.Compiler
{
    public class SymbolTable
    {
        private readonly Stack<Dictionary<string, Symbol>>
            _scopes = new();

        private readonly List<Symbol> _allSymbols = new();

        public int CurrentScopeLevel =>
            _scopes.Count - 1;

        public IReadOnlyList<Symbol> AllSymbols =>
            _allSymbols.AsReadOnly();

        public SymbolTable()
        {
            Reset();
        }

        // Reset symbol table
        public void Reset()
        {
            _scopes.Clear();
            _allSymbols.Clear();

            EnterScope();
        }

        // Create a new scope
        public void EnterScope()
        {
            _scopes.Push(
                new Dictionary<string, Symbol>(
                    StringComparer.Ordinal
                )
            );
        }

        // Remove current scope
        public void ExitScope()
        {
            // Never remove global scope
            if (_scopes.Count > 1)
            {
                _scopes.Pop();
            }
        }

        // Declare a new variable
        public bool Declare(
            string name,
            DataType type,
            int line,
            int column)
        {
            var currentScope = _scopes.Peek();

            // Reject duplicate declaration
            if (currentScope.ContainsKey(name))
            {
                return false;
            }

            var symbol = new Symbol(
                name,
                type,
                line,
                column,
                CurrentScopeLevel
            );

            currentScope.Add(name, symbol);
            _allSymbols.Add(symbol);

            return true;
        }

        // Search variable in available scopes
        public Symbol? Lookup(string name)
        {
            foreach (var scope in _scopes)
            {
                if (scope.TryGetValue(
                    name, out Symbol? symbol))
                {
                    return symbol;
                }
            }

            return null;
        }

        // Check current scope only
        public bool ExistsInCurrentScope(string name)
        {
            return _scopes.Peek().ContainsKey(name);
        }

        // Check all accessible scopes
        public bool Exists(string name)
        {
            return Lookup(name) != null;
        }
    }
}
