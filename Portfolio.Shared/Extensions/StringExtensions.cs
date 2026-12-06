namespace Portfolio.Shared.Extensions
{
    public static class StringExtensions
    {
        public static int ToInt32(this string input)
        {
            int result;
            try
            {
                result = Convert.ToInt32(input);
            }
            catch (Exception)
            {
                result = 0;
            }

            return result;
        }

        /// <summary>
        /// Capitalizes the first letter of every word ("and vicinity map" becomes "And Vicinity Map").
        /// A word starts after whitespace, a hyphen, a slash or an opening parenthesis. Other letters are left
        /// as they are, so acronyms such as "ADOT" or "U.S." keep their case.
        /// </summary>
        public static string ToTitleWords(this string? input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            var chars = input.ToCharArray();
            var startOfWord = true;
            for (var i = 0; i < chars.Length; i++)
            {
                var c = chars[i];
                if (startOfWord && char.IsLetter(c))
                    chars[i] = char.ToUpperInvariant(c);

                startOfWord = char.IsWhiteSpace(c) || c is '-' or '/' or '(';
            }

            return new string(chars);
        }
    }
}
