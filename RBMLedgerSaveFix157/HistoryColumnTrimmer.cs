using System.Text;

namespace RBMLedgerSaveFix157
{
    internal static class HistoryColumnTrimmer
    {
        internal const int DefaultMaxUtf8Bytes = 30000;

        internal static string TrimToUtf8ByteLimit(string value, int maxUtf8Bytes)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            int totalBytes = Encoding.UTF8.GetByteCount(value);
            if (totalBytes <= maxUtf8Bytes)
            {
                return value;
            }

            string[] columns = value.Split(',');
            for (int i = 0; i < columns.Length && totalBytes > maxUtf8Bytes; i++)
            {
                if (columns[i] == "-")
                {
                    continue;
                }

                int columnBytes = Encoding.UTF8.GetByteCount(columns[i]);
                columns[i] = "-";
                totalBytes -= columnBytes - 1;
            }

            return string.Join(",", columns);
        }
    }
}
