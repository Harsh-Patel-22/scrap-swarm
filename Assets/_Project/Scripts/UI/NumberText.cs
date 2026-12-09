using TMPro;

namespace ScrapSwarm.UI
{
    /// <summary>
    /// Writes a whole number (plus an optional suffix) into a TMP label through a reused char buffer, so
    /// counters that change often (coins, FPS) don't allocate a new string each time.
    /// </summary>
    public sealed class NumberText
    {
        private readonly char[] buffer = new char[24];
        private readonly string suffix;

        public NumberText(string suffix = "")
        {
            this.suffix = suffix;
        }

        public void Write(TMP_Text label, int value)
        {
            int length = 0;
            if (value < 0)
            {
                buffer[length++] = '-';
                value = -value;
            }

            // Digits come out backwards (lowest first), so write them then reverse that part.
            int digitsStart = length;
            do
            {
                buffer[length++] = (char)('0' + value % 10);
                value /= 10;
            }
            while (value > 0 && length < buffer.Length - suffix.Length);

            System.Array.Reverse(buffer, digitsStart, length - digitsStart);

            foreach (char c in suffix)
            {
                buffer[length++] = c;
            }

            label.SetCharArray(buffer, 0, length);
        }
    }
}
