using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace StackFix.Utils {
	internal record MatchResult(bool Success, int Index, int Length);

	internal interface IMatchablePattern {
		public MatchResult Match(string input, int startIndex = 0);
	}

	internal record ReplacementPattern(IMatchablePattern Pattern, string ReplacementFormat, params IEnumerable<object> ReplacementArgs) {
		private record StringPattern(string MatchString): IMatchablePattern {
			public MatchResult Match(string input, int startIndex) {
				int index = input.IndexOf(this.MatchString, startIndex);

				if(index < 0)
					return new(false, -1, 0);

				int length = this.MatchString.Length;

				return new(true, index, length);
			}

			public override string ToString() => $"[Pattern: \"{this.MatchString}\"]";
		}

		private record RegexPattern(Regex Matcher): IMatchablePattern {
			public MatchResult Match(string input, int startIndex) {
				Match match = this.Matcher.Match(input, startIndex);
				return new(match.Success, match.Index, match.Length);
			}

			public override string ToString() => $"[Pattern: /{this.Matcher}/]";
		}

		public ReplacementPattern(string Pattern, string ReplacementFormat, params IEnumerable<object> ReplacementArgs)
			: this(new StringPattern(Pattern), ReplacementFormat, ReplacementArgs) { }

		public ReplacementPattern(Regex Pattern, string ReplacementFormat, params IEnumerable<object> ReplacementArgs)
			: this(new RegexPattern(Pattern), ReplacementFormat, ReplacementArgs) { }

		public static string ApplyOrdered(string originalDescription, IEnumerable<ReplacementPattern> patterns) {
			StringBuilder finalDescriptionBuilder = new();

			int lastReplacementEndIndex = 0;
			foreach(ReplacementPattern replacementPattern in patterns) {
				if(lastReplacementEndIndex >= originalDescription.Length) {
					Plugin.Logging.LogWarning("Couldn't apply all StackFix pattern replacements before reaching the end of the quality-tiered item description.");
					break;
				}

				(IMatchablePattern pattern, string replacementFormat, IEnumerable<object> replacementArgs) = replacementPattern;

				if(pattern == null)
					throw new ArgumentNullException(nameof(replacementPattern.Pattern));

				MatchResult match = pattern.Match(originalDescription, lastReplacementEndIndex);

				if(!match.Success) {
					Plugin.Logging.LogWarning($"Couldn't match {pattern} from string index {lastReplacementEndIndex}, to apply StackFix replacement.");
					continue;
				}

				string previous = originalDescription[lastReplacementEndIndex..match.Index];
				string replacement = string.Format(CultureInfo.InvariantCulture, replacementFormat, [.. replacementArgs]);

				finalDescriptionBuilder.Append(previous);
				finalDescriptionBuilder.Append(replacement);

				lastReplacementEndIndex = match.Index + match.Length;

#if DEBUG
				Plugin.Logging.LogDebug($"Matched {pattern} and appended to final string:\n\"{previous}\"\n\"{replacement}\"");
#endif
			}

			if(lastReplacementEndIndex < originalDescription.Length) {
				string remainder = originalDescription[lastReplacementEndIndex..];
				finalDescriptionBuilder.Append(remainder);
			}

			return finalDescriptionBuilder.ToString();
		}
	}
}
