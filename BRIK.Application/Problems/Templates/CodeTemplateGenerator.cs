using System;
using System.Collections.Generic;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Problems.Templates
{
    public sealed class CodeTemplateGenerator : ICodeTemplateGenerator
    {
        private readonly FunctionSignatureParser _parser;
        private readonly Dictionary<Language, ILanguageCodeTemplateStrategy> _strategies;

        public CodeTemplateGenerator(
            FunctionSignatureParser parser,
            IEnumerable<ILanguageCodeTemplateStrategy> strategies)
        {
            if (parser == null) throw new ArgumentNullException("parser");
            if (strategies == null) throw new ArgumentNullException("strategies");

            _parser = parser;
            _strategies = new Dictionary<Language, ILanguageCodeTemplateStrategy>();

            foreach (var strategy in strategies)
            {
                if (strategy != null)
                    _strategies[strategy.Language] = strategy;
            }
        }

        public Result<string> Generate(string signatureJson, Language language)
        {
            var parsed = _parser.Parse(signatureJson);
            if (parsed.IsFailure)
                return Result<string>.Failure(parsed.Error);

            return Generate(parsed.Value, language);
        }

        public Result<string> Generate(FunctionSignature signature, Language language)
        {
            if (signature == null) throw new ArgumentNullException("signature");

            ILanguageCodeTemplateStrategy strategy;
            if (!_strategies.TryGetValue(language, out strategy))
            {
                return Result<string>.Failure(
                    Error.Validation("Language.Unsupported", "Ngôn ngữ không được hỗ trợ."));
            }

            return Result<string>.Success(strategy.Generate(signature));
        }
    }
}
