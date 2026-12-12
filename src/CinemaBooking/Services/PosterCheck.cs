// checks many poster files at once for the admin film import with Parallel.ForEach, card 500 (owner: irwin)
// a poster must exist, be a real JPG or PNG and be at most 5 MB. the rules for one file come from PosterImport.Check,
// and this class also reads the first bytes so a renamed text file is not taken for a picture
// the pseudocode and complexity are in docs/design/poster-check.md. no List or other .NET collection is used
using System;
using System.IO;
using System.Threading.Tasks;

namespace CinemaBooking.Services
{
    public static class PosterCheck
    {
        public const string NOT_PICTURE_TEXT = "The file is not a real JPG or PNG picture";

        // a real JPG starts with these 3 bytes and a real PNG with these 8 bytes
        private static readonly byte[] JPG_START = { 0xFF, 0xD8, 0xFF };
        private static readonly byte[] PNG_START = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        // checks one poster file. gives back "" when it is good, otherwise the reason
        public static string CheckOne(string? path)
        {
            if (!PosterImport.Check(path, out string error_message))
            {
                return error_message;
            }

            byte[] first_bytes = new byte[PNG_START.Length];
            int read_count;

            using (FileStream stream = File.OpenRead(path!.Trim()))
            {
                read_count = stream.Read(first_bytes, 0, first_bytes.Length);
            }

            if (StartsWith(first_bytes, read_count, JPG_START) || StartsWith(first_bytes, read_count, PNG_START))
            {
                return "";
            }

            return NOT_PICTURE_TEXT;
        }

        // checks every file, one after the other. results[i] is the answer for paths[i]
        public static string[] CheckAllOneByOne(string[] paths)
        {
            string[] results = new string[paths.Length];

            for (int index = 0; index < paths.Length; index++)
            {
                results[index] = CheckOne(paths[index]);
            }

            return results;
        }

        // checks every file at the same time with Parallel.ForEach. results[i] is the answer for paths[i]
        // each thread only writes its own index, so no lock is needed and the order is the order of the files
        public static string[] CheckAllParallel(string[] paths)
        {
            string[] results = new string[paths.Length];

            Parallel.ForEach(paths, (path, loop_state, index) =>
            {
                results[index] = CheckOne(path);
            });

            return results;
        }

        // every problem together, one line each as "file name: reason", in the order of the files
        // gives back "" when every poster is good
        public static string Report(string[] paths, string[] results)
        {
            string report = "";

            for (int index = 0; index < paths.Length; index++)
            {
                if (results[index] != "")
                {
                    if (report != "")
                    {
                        report += Environment.NewLine;
                    }

                    report += Path.GetFileName(paths[index]) + ": " + results[index];
                }
            }

            return report;
        }

        // true when the bytes that were read start with the given start bytes
        private static bool StartsWith(byte[] bytes, int read_count, byte[] start)
        {
            if (read_count < start.Length)
            {
                return false;
            }

            for (int index = 0; index < start.Length; index++)
            {
                if (bytes[index] != start[index])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
