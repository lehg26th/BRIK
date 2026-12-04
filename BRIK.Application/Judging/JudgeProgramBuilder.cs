using System;
using System.Collections.Generic;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Enums;

namespace BRIK.Application.Judging
{
    /// <summary>
    /// Picks the <see cref="IJudgeDriverStrategy"/> of a language (Strategy + simple registry, like
    /// <see cref="Problems.Templates.CodeTemplateGenerator"/>). Stateless; registered as a singleton.
    /// </summary>
    public sealed class JudgeProgramBuilder : IJudgeProgramBuilder
    {
        private readonly FunctionSignatureParser _parser;
        private readonly Dictionary<Language, IJudgeDriverStrategy> _strategies = new Dictionary<Language, IJudgeDriverStrategy>();

        public JudgeProgramBuilder(FunctionSignatureParser parser, IEnumerable<IJudgeDriverStrategy> strategies)
        {
            if (parser == null) throw new ArgumentNullException("parser");
            if (strategies == null) throw new ArgumentNullException("strategies");

            _parser = parser;
            foreach (var strategy in strategies)
            {
                if (strategy == null) throw new ArgumentException("Strategy list contains null.", "strategies");
                if (_strategies.ContainsKey(strategy.Language))
                    throw new ArgumentException("Duplicate judge driver for " + strategy.Language + ".", "strategies");

                _strategies.Add(strategy.Language, strategy);
            }
        }

        public Result<string> Build(string signatureJson, string userCode, Language language)
        {
            var parsed = _parser.Parse(signatureJson);
            if (parsed.IsFailure) return Result<string>.Failure(parsed.Error);

            return Build(parsed.Value, userCode, language);
        }

        public Result<string> Build(FunctionSignature signature, string userCode, Language language)
        {
            if (signature == null) throw new ArgumentNullException("signature");
            if (userCode == null) throw new ArgumentNullException("userCode");

            IJudgeDriverStrategy strategy;
            if (!_strategies.TryGetValue(language, out strategy))
            {
                var message = language == Language.Cpp
                    ? "Chưa hỗ trợ chấm bài bằng C++."
                    : "Ngôn ngữ không được hỗ trợ để chấm bài.";
                return Result<string>.Failure(Error.Validation(JudgingErrorCodes.LanguageNotSupported, message));
            }

            return Result<string>.Success(strategy.BuildProgram(signature, StripLeadingBom(userCode)));
        }

        /// <summary>
        /// A BOM pasted from an editor is fine at the start of a file but not in the middle, where the
        /// user's code ends up after the driver prefix (C# and Python both reject it there).
        /// </summary>
        private static string StripLeadingBom(string code)
        {
            return code.Length > 0 && code[0] == '﻿' ? code.Substring(1) : code;
        }
    }
}
