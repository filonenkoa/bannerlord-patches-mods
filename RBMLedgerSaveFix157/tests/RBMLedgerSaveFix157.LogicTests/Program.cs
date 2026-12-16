using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace RBMLedgerSaveFix157
{
    internal static class Program
    {
        private static int _failures;

        internal static int Main()
        {
            Run("short history is returned unchanged", TestShortUnchanged);
            Run("empty and null values are ignored", TestNullOrEmpty);
            Run("trims oldest columns to fit the byte limit", TestTrimsOldestColumns);
            Run("preserves column count and newest columns", TestPreservesColumnsAndNewest);
            Run("counts UTF-8 bytes rather than characters", TestCountsUtf8Bytes);
            Run("skips columns already cleared to dash", TestSkipsClearedColumns);
            Run("replaces a single oversized column with dash", TestSingleOversizedColumn);
            Run("realistic ledger history fits the save limit with recent days intact", TestRealisticLedgerHistory);

            Console.WriteLine(_failures == 0 ? "ALL PASS" : _failures + " FAILURE(S)");
            return _failures == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS: " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name + " -> " + ex.Message);
            }
        }

        private static void TestShortUnchanged()
        {
            string input = "LIncome=10;LExpense=-5";
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit(input, 100);
            AssertEqual(input, result, "unchanged value");
        }

        private static void TestNullOrEmpty()
        {
            Assert(HistoryColumnTrimmer.TrimToUtf8ByteLimit(null, 10) == null, "null");
            AssertEqual(string.Empty, HistoryColumnTrimmer.TrimToUtf8ByteLimit(string.Empty, 10), "empty");
        }

        private static void TestTrimsOldestColumns()
        {
            // "aaaa" + "," + "bbbb" = 9 bytes. Limit 6 forces the oldest column to "-".
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit("aaaa,bbbb", 6);
            AssertEqual("-,bbbb", result, "trimmed value");
            Assert(Encoding.UTF8.GetByteCount(result) <= 6, "fits limit");
        }

        private static void TestPreservesColumnsAndNewest()
        {
            string input = "old1,old2,new1,new2";
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit(input, 13);
            string[] columns = result.Split(',');
            AssertEqual("-,-,new1,new2", result, "trimmed value");
            AssertEqual(4, columns.Length, "column count");
            AssertEqual("new2", columns[3], "newest column");
            AssertEqual("new1", columns[2], "second newest column");
            Assert(Encoding.UTF8.GetByteCount(result) <= 13, "fits limit");
        }

        private static void TestCountsUtf8Bytes()
        {
            // Cyrillic letters are 2 bytes each in UTF-8: "ЖЖЖ,да" = 6 + 1 + 4 = 11 bytes, 6 chars.
            string input = "ЖЖЖ,да";
            AssertEqual(11, Encoding.UTF8.GetByteCount(input), "input byte length");
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit(input, 7);
            AssertEqual("-,да", result, "trimmed Cyrillic history");
            Assert(Encoding.UTF8.GetByteCount(result) <= 7, "fits UTF-8 limit");
        }

        private static void TestSkipsClearedColumns()
        {
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit("-,-,aaaaa", 5);
            AssertEqual("-,-,-", result, "cleared columns stay and next oldest is trimmed");
        }

        private static void TestSingleOversizedColumn()
        {
            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit("0123456789", 3);
            AssertEqual("-", result, "oversized single column");
        }

        private static void TestRealisticLedgerHistory()
        {
            var columns = new List<string>();
            for (int day = 0; day < 50; day++)
            {
                var sb = new StringBuilder();
                sb.Append("LTribute Income=").Append(200 + day);
                for (int line = 0; line < 15; line++)
                {
                    sb.Append(";LImproved garrison training of Castle ").Append(line).Append('=').Append(-40000 - day * 10 - line);
                }
                sb.Append(";#adj=-123");
                columns.Add(sb.ToString());
            }

            string input = string.Join(",", columns);
            Assert(Encoding.UTF8.GetByteCount(input) > HistoryColumnTrimmer.DefaultMaxUtf8Bytes, "input exceeds default limit");

            string result = HistoryColumnTrimmer.TrimToUtf8ByteLimit(input, HistoryColumnTrimmer.DefaultMaxUtf8Bytes);
            string[] resultColumns = result.Split(',');
            AssertEqual(columns.Count, resultColumns.Length, "column count preserved");
            Assert(Encoding.UTF8.GetByteCount(result) <= HistoryColumnTrimmer.DefaultMaxUtf8Bytes, "fits default limit");
            for (int i = columns.Count - 30; i < columns.Count; i++)
            {
                AssertEqual(columns[i], resultColumns[i], "recent column " + i);
            }
            AssertEqual("-", resultColumns[0], "oldest column cleared");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(message + ": expected " + expected + ", got " + actual);
            }
        }
    }
}
